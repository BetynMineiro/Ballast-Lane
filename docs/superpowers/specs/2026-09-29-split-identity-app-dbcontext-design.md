# Separação do `BallastDbContext` em contexts Identity e App

- **Data:** 2026-09-29
- **Status:** aprovado, aguardando plano de implementação
- **Escopo:** `backend/src/Ballast.Adapters.PostgresSQL`, `backend/src/Ballast.Api`, `CLAUDE.md`

## Objetivo

Hoje um único `BallastDbContext` carrega ASP.NET Core Identity, as entidades de token de auth e todo
o domínio de pipeline. Separar em dois DbContexts — um de Identity, um de aplicação — seguindo o
padrão .NET de um context por bounded context, para que a fronteira entre autenticação e domínio
seja explícita no código, no modelo EF e no banco.

Não há mudança de comportamento: nenhum contrato HTTP muda, nenhuma regra de negócio muda, nenhuma
coluna muda de tipo. É um refactor estrutural.

### Sucesso

1. `BallastIdentityDbContext` e `BallastAppDbContext` existem, sem entidade compartilhada.
2. Tabelas de Identity vivem no schema `identity`; tabelas de aplicação no schema `app`.
3. Cada context tem sua própria `__EFMigrationsHistory`, no seu próprio schema.
4. As suítes existentes continuam verdes sem alteração: 161 unit + 27 E2E.
5. Um banco criado do zero pela API sobe com os dois schemas e o seed funcionando.

### Fora de escopo

- Frontend (nenhuma mudança de contrato HTTP).
- Extrair Identity para um serviço ou banco próprio.
- Qualquer mudança nas stores além do tipo de context injetado.
- Renomear ou remodelar entidades.

## Contexto descoberto

Levantamento feito antes do design, contra o código atual:

- `BallastDbContext` herda `IdentityDbContext<ApplicationUser, ApplicationRole, Guid>` e declara
  11 DbSets: 3 de auth + 8 de aplicação (incluindo `StoredFiles`).
- **Não existe nenhuma FK cruzada entre os dois mundos.** Os campos de auditoria
  `CreatedByUserId` / `UpdatedByUserId` em `Ballast.Domain/Entities/Common/BaseEntity.cs` são
  `Guid?` simples, sem propriedade de navegação para `ApplicationUser` e sem `HasOne(...)` no
  `OnModelCreating`. Essa é a condição que torna o split possível.
- Nenhuma porta em `Ballast.Application/Interfaces/` expõe o DbContext. Todas as stores dependem
  só de interfaces, e todos os consumidores dependem só das portas.
- Consumidores do tipo `BallastDbContext` fora das stores: apenas
  `Ballast.Api/BallastProgramSetup.cs::RunSeedOnStartupAsync`.
- Existe uma única migration, `20260720192549_InitialCreate`, mais o snapshot.
- Os E2E selecionam o provider InMemory via `Testing:UseInMemoryDatabase=true`, definido em
  `Ballast.Tests.E2E/Infrastructure/BallastWebApplicationFactory.cs`. Nenhum teste referencia o
  tipo do DbContext diretamente.

## Decisões

Três decisões tomadas com o usuário, cada uma com a alternativa rejeitada registrada.

### D1 — Mesmo banco físico, schemas separados

Um único PostgreSQL `ballast`, uma connection string (`ConnectionStrings:Default`). Identity no
schema `identity`, aplicação no schema `app`.

**Por quê:** separação lógica e de modelo real, visível no banco, sem custo operacional de um
segundo banco e preservando backup/restore atômico.

**Rejeitado:** (a) mesmo schema `public` para os dois — a fronteira ficaria invisível no banco e
nada impediria uma FK cruzada depois; (b) dois bancos separados — isolamento máximo, mas exigiria
duas connection strings, mais infra local e eliminaria transação atômica entre os dois, sem
necessidade atual que justifique.

### D2 — Reset das migrations

A `InitialCreate` única e o snapshot são apagados; duas `InitialCreate` limpas são geradas, uma por
context, já criando as tabelas nos schemas corretos.

**Por quê:** não há dado real a preservar em nenhum ambiente (confirmado com o usuário); só existe
banco local descartável. Histórico limpo e nenhum SQL de movimentação.

**Rejeitado:** manter a migration existente e escrever incrementais com `ALTER TABLE ... SET SCHEMA`
mais rebaseline das tabelas de histórico. Seria necessário se houvesse dado a preservar; exigiria
SQL manual, rollback plan documentado e ensaio contra dump.

**Consequência operacional:** quem tiver banco local precisa rodar `docker compose down -v` e
`docker compose up -d`. Isso vai no resumo do PR.

### D3 — Um projeto, duas pastas

Mantém `Ballast.Adapters.PostgresSQL` como único projeto, organizado em `Identity/` e `App/`.

**Por quê:** a fronteira de namespace + modelo EF + schema é suficiente para o objetivo, sem inflar
a solution nem duplicar `PackageReference`s.

**Rejeitado:** dois projetos de adapter (`Ballast.Adapters.Identity.PostgresSQL` e
`Ballast.Adapters.App.PostgresSQL`). Tornaria a fronteira imposta pelo compilador, mas ao custo de
dois `.csproj` e duas entradas na solution. Caminho aberto para o futuro se o Identity um dia
precisar virar serviço próprio.

## Design

### Modelo e schemas

| `BallastIdentityDbContext` → schema `identity` | `BallastAppDbContext` → schema `app` |
|---|---|
| herda `IdentityDbContext<ApplicationUser, ApplicationRole, Guid>` (tabelas `AspNet*`) | herda `DbContext` |
| `RefreshTokens` | `PipelineProjects`, `ArtifactVersions`, `PipelineArtifacts` |
| `PasswordResetCodes` | `PipelineVersionFiles`, `PipelineInputDocuments` |
| `EmailConfirmationTokens` | `PipelineFinalArtifacts`, `PipelineHtmlPocs`, `StoredFiles` |

Cada context chama `builder.HasDefaultSchema("identity")` / `builder.HasDefaultSchema("app")` como
primeira instrução do `OnModelCreating`, antes de `base.OnModelCreating(builder)` no caso do
Identity. As configurações `ToTable("...")` existentes permanecem **sem schema explícito** e herdam
o default — nenhuma outra linha de mapeamento muda. Toda a configuração de entidade (chaves,
`HasMaxLength`, índices, conversões de enum) é transplantada literalmente do `OnModelCreating`
atual, sem edição.

`StoredFiles` fica no context de aplicação: é armazenamento de bytes do pipeline, referenciado
pelas entidades de pipeline via `StorageObjectPath`, sem relação com Identity.

### Invariante permanente

**Nenhuma entidade de aplicação pode ter FK ou propriedade de navegação para uma entidade de
Identity.** Referências a usuário permanecem `Guid?` sem navegação, resolvidas na camada de
aplicação quando necessário. Essa invariante é o que sustenta a separação; será registrada como
comentário de documentação no topo de `BallastAppDbContext`.

### Estrutura de arquivos

```
Ballast.Adapters.PostgresSQL/
  Identity/
    BallastIdentityDbContext.cs            novo
    BallastIdentityDbContextFactory.cs     novo
    IdentityPersistenceModule.cs           novo
    IdentitySeed.cs                        movido da raiz
    Migrations/                            novo (gerado)
    Stores/
      RefreshTokenStore.cs                 movido
      PasswordResetCodeStore.cs            movido
      EmailConfirmationTokenStore.cs       movido
      UserRevocationCheck.cs               movido (IUserRevocationCheck + IPasswordResetStatusChecker)
      UsersWithRolesPageQuery.cs           movido
  App/
    BallastAppDbContext.cs                 novo
    BallastAppDbContextFactory.cs          novo
    AppPersistenceModule.cs                novo
    Migrations/                            novo (gerado)
    Stores/
      PipelineProjectStore.cs              movido
      PipelineExecutionStore.cs            movido
      PipelineInputDocumentStore.cs        movido
      PipelineFinalArtifactStore.cs        movido
      PipelineHtmlPocStore.cs              movido
    Storage/
      StoredFile.cs                        movido
      StorageService.cs                    movido
  BallastPersistenceModule.cs              vira composição
```

Deletados: `BallastDbContext.cs`, `BallastDbContextFactory.cs`, `IdentityAdapterModule.cs`
(absorvido por `IdentityPersistenceModule.cs`), `Migrations/` da raiz.

O `.csproj` tem hoje `<Folder Include="Migrations\" />`, que passa a apontar para uma pasta
inexistente — remover essa entrada (ou trocá-la pelas duas novas; `<Folder>` só afeta a exibição na
IDE, não a compilação).

Namespaces acompanham as pastas: `Ballast.Adapters.PostgresSQL.Identity`,
`.Identity.Stores`, `.App`, `.App.Stores`, `.App.Storage`.

Nas stores movidas, a única edição é o tipo do parâmetro primário do construtor
(`BallastDbContext db` → `BallastIdentityDbContext db` ou `BallastAppDbContext db`) e os `using`.
Nenhum corpo de método muda.

### Composição de DI

`BallastApiModule` **não muda**. `AddBallastPersistence(configuration)` continua sendo a chamada
única e passa a compor os dois módulos:

```csharp
public static IServiceCollection AddBallastPersistence(this IServiceCollection services, IConfiguration configuration)
{
    services.AddBallastIdentityPersistence(configuration);
    services.AddBallastAppPersistence(configuration);
    return services;
}
```

Cada módulo registra o seu context e as suas stores. A seleção de provider é extraída para um
helper privado compartilhado (`internal static class BallastProviderSelection`) que recebe o
`DbContextOptionsBuilder`, a `IConfiguration`, o sufixo do nome InMemory e o schema, aplicando:

- **InMemory** (E2E) quando `Testing:UseInMemoryDatabase=true` ou a env var
  `Testing__UseInMemoryDatabase=true`. Cada context recebe **nome próprio** —
  `{dbName}-identity` e `{dbName}-app` — para não compartilhar store.
- **Npgsql** caso contrário, com `MigrationsAssembly` e `MigrationsHistoryTable` explícitos.

`AddBallastIdentity` (registro do ASP.NET Core Identity) passa a fazer
`.AddEntityFrameworkStores<BallastIdentityDbContext>()`; o resto da configuração (política de
senha, lockout, `PasswordHasherOptions` PBKDF2-SHA512 600k) permanece idêntico.

### Migrations

Cada context define a sua tabela de histórico **explicitamente**:

```csharp
options.UseNpgsql(conn, npgsql =>
{
    npgsql.MigrationsAssembly(typeof(BallastIdentityDbContext).Assembly.GetName().Name!);
    npgsql.MigrationsHistoryTable("__EFMigrationsHistory", "identity");
});
```

Isso não é redundante com `HasDefaultSchema`: a tabela de histórico é resolvida pelas opções
relacionais, não pelo schema default do modelo. Deixar implícito arrisca os dois contexts
disputarem a mesma `public.__EFMigrationsHistory`, cada um enxergando as migrations do outro como
pendentes ou desconhecidas. Explícito é a única forma segura.

Geração:

```bash
cd backend
git rm -r src/Ballast.Adapters.PostgresSQL/Migrations

dotnet ef migrations add InitialCreate \
  --project src/Ballast.Adapters.PostgresSQL --startup-project src/Ballast.Api \
  --context BallastIdentityDbContext --output-dir Identity/Migrations

dotnet ef migrations add InitialCreate \
  --project src/Ballast.Adapters.PostgresSQL --startup-project src/Ballast.Api \
  --context BallastAppDbContext --output-dir App/Migrations
```

Com dois `IDesignTimeDbContextFactory<>` no mesmo assembly, `--context` passa a ser obrigatório em
todo comando `dotnet ef`. Os dois factories replicam a resolução de configuração do factory atual
(base path `../Ballast.Api`, `appsettings.json` + `appsettings.Development.json` + env vars,
fallback para a connection string local padrão).

Cada `InitialCreate` deve emitir o `CREATE SCHEMA` correspondente — o EF gera isso automaticamente
a partir do `HasDefaultSchema`; confirmar na revisão do arquivo gerado.

### Startup

`RunSeedOnStartupAsync` migra os dois contexts, cada um ainda guardado por `IsRelational()`
(o provider InMemory dos E2E lança em `MigrateAsync`), e só então roda o seed:

```csharp
using var scope = app.Services.CreateScope();

var identityDb = scope.ServiceProvider.GetRequiredService<BallastIdentityDbContext>();
if (identityDb.Database.IsRelational())
    await identityDb.Database.MigrateAsync();

var appDb = scope.ServiceProvider.GetRequiredService<BallastAppDbContext>();
if (appDb.Database.IsRelational())
    await appDb.Database.MigrateAsync();

await IdentitySeed.SeedAsync(scope.ServiceProvider);
```

Identity primeiro, por determinismo — não há dependência real entre os dois. `IdentitySeed` não
muda: opera via `UserManager` / `RoleManager`, que já resolvem pelo context de Identity.

## Risco a verificar primeiro

**O provider InMemory tolera `HasDefaultSchema`?** Os E2E rodam InMemory e o código atual já usa
`ToTable(...)` sem problema, o que sugere que anotações relacionais são simplesmente ignoradas —
mas `HasDefaultSchema` não é exercitado hoje.

Essa verificação é o **primeiro passo da implementação**, antes de mover qualquer arquivo: adicionar
`HasDefaultSchema` ao `BallastDbContext` atual, rodar `dotnet test src/Ballast.Tests.E2E/`,
confirmar verde, reverter.

Se falhar, o fallback é aplicar o schema condicionalmente dentro do `OnModelCreating`, guardado por
`Database.IsRelational()`. Descobrir isso depois de mover os 13 arquivos custaria muito mais caro.

## Testes

Refactor puro, sem comportamento novo: **nenhum teste novo**. As suítes existentes são a rede de
segurança correta, e mantê-las verdes sem editá-las é justamente a prova de que o split preservou o
comportamento. Editar um teste para acomodar o refactor seria sinal de que algo vazou.

```bash
cd backend
dotnet format backend.slnx --verify-no-changes
dotnet build backend.slnx
dotnet test src/Ballast.Tests/          # esperado: 161 verdes
dotnet test src/Ballast.Tests.E2E/      # esperado: 27 verdes
```

### Verificação manual obrigatória

Os E2E rodam InMemory e portanto **não exercitam schema nem migration**. O caminho relacional só é
coberto manualmente:

```bash
cd backend
docker compose down -v && docker compose up -d
dotnet run --project src/Ballast.Api
```

Confirmar via psql:

1. Schemas `identity` e `app` existem.
2. `identity.__EFMigrationsHistory` e `app.__EFMigrationsHistory` existem, uma linha cada.
3. Tabelas `AspNet*`, `RefreshTokens`, `PasswordResetCodes`, `EmailConfirmationTokens` no schema
   `identity`; as 8 de aplicação no schema `app`.
4. Nenhuma tabela de negócio remanescente em `public`.
5. `identity."AspNetUsers"` contém `admin@admin.com` e `client@client.com`.
6. Login em `/v1/ballast/auth/login` com `admin@admin.com` / `Admin@123` retorna token.

Frontend não é tocado; `npm run check` fica fora do escopo.

## Documentação

`CLAUDE.md` descreve o context unificado em vários pontos e fica desatualizado por esta mudança.
Atualizar, no mesmo PR:

- O bullet **State** da seção Project Overview.
- O bullet **Auth** (menciona `BallastDbContext` e `AddBallastPersistence`).
- A seção **Auth database (PostgreSQL)** — comandos `dotnet ef` agora exigem `--context` e o
  `--output-dir` mudou.
- A linha de `Ballast.Adapters.PostgresSQL` no diagrama de Architecture.
- A seção **Key Files**.
- A tabela do Agent Pipeline menciona `BallastDbContext` como destino dos artefatos.

## Sequência de commits

Granular para permitir rollback por etapa, conforme a disciplina do repo:

**Passo 0 (não gera commit):** verificação do risco de `HasDefaultSchema` no InMemory descrita
acima — alterar, testar, reverter. Registrar o resultado no resumo do PR. Se falhar, o design do
passo 1 incorpora o fallback condicional antes de seguir.

1. `refactor(db): dividir BallastDbContext em Identity e App contexts` — novos contexts, factories,
   stores movidas, módulos de DI. Build verde.
2. `refactor(db): regenerar migrations por context com schemas separados` — reset e geração das
   duas `InitialCreate`.
3. `refactor(api): migrar os dois contexts no startup` — `RunSeedOnStartupAsync`.
4. `docs: atualizar CLAUDE.md para os dois DbContexts`.

Se uma etapa quebrar um verde anterior e a correção não for óbvia em ~15 min, reverter o commit da
etapa antes de seguir.

## Definição de done

- [ ] Os quatro comandos de verificação verdes, com os números de teste preservados (161 / 27).
- [ ] Verificação manual do caminho relacional concluída, com os 6 pontos confirmados.
- [ ] `BallastDbContext`, `BallastDbContextFactory` e `IdentityAdapterModule` não existem mais.
- [ ] Nenhuma FK cross-context introduzida; invariante documentada em `BallastAppDbContext`.
- [ ] `CLAUDE.md` atualizado.
- [ ] Sem warnings novos, sem warnings silenciados, sem segredos commitados.
- [ ] Resumo do PR avisa que bancos locais precisam de `docker compose down -v`.
