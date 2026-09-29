# Split do BallastDbContext em Identity e App — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Separar o `BallastDbContext` unificado em `BallastIdentityDbContext` (schema `identity`) e `BallastAppDbContext` (schema `app`), sem mudar comportamento algum.

**Architecture:** Dois DbContexts no mesmo projeto `Ballast.Adapters.PostgresSQL`, organizados em `Identity/` e `App/`, sobre o mesmo banco PostgreSQL e a mesma connection string, separados por schema. Cada context tem sua própria `__EFMigrationsHistory` (declarada explicitamente), seu design-time factory, suas migrations e seu módulo de DI. A seleção de provider (Npgsql vs InMemory dos E2E) é extraída para um helper compartilhado.

**Tech Stack:** .NET 10, EF Core (Npgsql + InMemory), ASP.NET Core Identity, xUnit, Moq.

**Spec:** `docs/superpowers/specs/2026-09-29-split-identity-app-dbcontext-design.md`

## Global Constraints

- **Nenhuma FK ou propriedade de navegação entre entidades de aplicação e de Identity.** Referências a usuário permanecem `Guid?` sem navegação.
- **Só LINQ provider-agnóstico nas stores** — sem `ExecuteDelete` / `ExecuteUpdate` / SQL bruto, senão o provider InMemory dos E2E quebra.
- **Nenhum corpo de método de store muda.** Nas stores movidas, as únicas edições permitidas são: o tipo do parâmetro do construtor, o `namespace` e os `using`.
- **Baseline de testes a preservar:** 161 unit + 27 E2E. O plano adiciona **6** unit tests novos (todos na Task 1), então o alvo final é **167 unit + 27 E2E**.
- **Sem warnings novos, sem warnings silenciados** (`#pragma warning disable`, `[ExcludeFromCodeCoverage]` proibidos para calar warning legítimo).
- **Nenhum segredo commitado.** Connection strings reais ficam em User Secrets.
- Schemas: `identity` e `app`, exatamente esses nomes, minúsculos.
- Nomes de tipo: `BallastIdentityDbContext`, `BallastAppDbContext`.
- Commits em Conventional Commits, encerrados com `Co-Authored-By: Claude Opus 5 (1M context) <noreply@anthropic.com>`.

## Review Focus

Cinco modos de falha que o spec implica e que as suítes existentes **não** exercitam, do mais provável ao menos. Cada um recebeu teste ou verificação numa task:

1. **Colisão da `__EFMigrationsHistory`** — se os dois contexts caírem na mesma tabela de histórico, cada startup vê as migrations do outro como desconhecidas e o `MigrateAsync` falha ou reaplica. Os E2E rodam InMemory e nunca tocam migration. → coberto pelo teste de Task 1 Step 9 e pela verificação manual de Task 5.
2. **FK cruzada reintroduzida** — nada hoje impede alguém adicionar `HasOne<ApplicationUser>()` numa entidade de pipeline, o que quebraria a separação silenciosamente e só apareceria como erro de migration. → coberto pelo teste de arquitetura de Task 1 Step 5.
3. **`HasDefaultSchema` incompatível com o provider InMemory** — anotação relacional num provider não-relacional pode lançar em tempo de construção do modelo, derrubando os 27 E2E de uma vez. → coberto pela Task 0, antes de qualquer movimentação de arquivo.
4. **Os dois contexts compartilhando o mesmo banco InMemory nos E2E** — se ambos usarem o mesmo nome, o store InMemory é compartilhado e o estado vaza entre eles. → coberto pelo teste de Task 1 Step 7.
5. **Tabela órfã remanescente em `public`** — o reset das migrations recria tudo nos schemas novos, mas um banco local não zerado mantém as tabelas antigas em `public`, e a app roda sem erro lendo as tabelas erradas. → coberto pela verificação manual de Task 5, ponto 4.

---

## Estrutura de arquivos

| Arquivo | Responsabilidade |
|---|---|
| `Identity/BallastIdentityDbContext.cs` | Modelo de Identity + tokens de auth, schema `identity` |
| `Identity/BallastIdentityDbContextFactory.cs` | Design-time factory p/ `dotnet ef --context BallastIdentityDbContext` |
| `Identity/IdentityPersistenceModule.cs` | DI: context de Identity + 6 stores + registro do ASP.NET Identity |
| `Identity/IdentitySeed.cs` | Seed idempotente de roles/usuários (movido, inalterado) |
| `Identity/Stores/*.cs` | 5 arquivos de store (movidos) |
| `Identity/Migrations/` | Migrations do context de Identity |
| `App/BallastAppDbContext.cs` | Modelo de pipeline + storage, schema `app` |
| `App/BallastAppDbContextFactory.cs` | Design-time factory p/ `dotnet ef --context BallastAppDbContext` |
| `App/AppPersistenceModule.cs` | DI: context de App + 5 stores de pipeline + storage |
| `App/Stores/*.cs` | 5 arquivos de store (movidos) |
| `App/Storage/*.cs` | `StoredFile` + `StorageService` (movidos) |
| `App/Migrations/` | Migrations do context de App |
| `BallastProviderSelection.cs` | Helper interno: escolhe Npgsql vs InMemory, aplica migrations assembly e history table |
| `BallastPersistenceModule.cs` | Composição: chama os dois módulos |

**Convenção de namespace deliberada:** os três arquivos de módulo (`BallastPersistenceModule`, `IdentityPersistenceModule`, `AppPersistenceModule`) ficam no namespace raiz `Ballast.Adapters.PostgresSQL`, mesmo estando em subpastas. Eles são a superfície pública de composição do assembly, e isso mantém `Ballast.Api/BallastApiModule.cs` literalmente inalterado. Todos os outros arquivos seguem pasta = namespace.

Deletados ao fim: `BallastDbContext.cs`, `BallastDbContextFactory.cs`, `IdentityAdapterModule.cs`, `Migrations/` da raiz, `Identity/` e `Pipeline/` e `Storage/` antigos (viram subpastas).

---

## Task 0: Verificar `HasDefaultSchema` no provider InMemory

Spike. Não gera commit. **Executar antes de qualquer outra task** — se falhar, o design de Task 1 muda.

**Files:**
- Modify (temporariamente): `backend/src/Ballast.Adapters.PostgresSQL/BallastDbContext.cs`

- [ ] **Step 1: Adicionar `HasDefaultSchema` ao context atual**

Em `BallastDbContext.OnModelCreating`, inserir como primeira linha do método, antes de `base.OnModelCreating(builder)`:

```csharp
builder.HasDefaultSchema("identity");
```

- [ ] **Step 2: Rodar os E2E**

```bash
cd backend && dotnet test src/Ballast.Tests.E2E/
```

Esperado: **27 verdes**. Isso prova que o provider InMemory ignora a anotação de schema em vez de lançar.

- [ ] **Step 3: Reverter**

```bash
cd backend && git checkout -- src/Ballast.Adapters.PostgresSQL/BallastDbContext.cs
```

- [ ] **Step 4: Registrar o resultado**

Anotar no resumo do PR: "InMemory tolera `HasDefaultSchema` — verificado, 27 E2E verdes."

**Se os E2E falharem:** não prossiga com o plano como escrito. O fallback é envolver a chamada em cada context:

```csharp
if (Database.IsRelational())
    builder.HasDefaultSchema(SchemaName);
```

e ajustar os testes de schema de Task 1 (Steps 9 e 11) para construir o context com Npgsql — o que eles já fazem. Reporte a mudança antes de seguir.

---

## Task 1: Criar os dois DbContexts e o helper de provider

Cria os tipos novos **sem** remover o `BallastDbContext` antigo. Ao fim desta task o app ainda roda no context antigo; os novos existem e são validados por testes. Isso mantém a task independentemente testável.

**Files:**
- Create: `backend/src/Ballast.Adapters.PostgresSQL/BallastProviderSelection.cs`
- Create: `backend/src/Ballast.Adapters.PostgresSQL/Identity/BallastIdentityDbContext.cs`
- Create: `backend/src/Ballast.Adapters.PostgresSQL/App/BallastAppDbContext.cs`
- Modify: `backend/src/Ballast.Tests/Ballast.Tests.csproj` (adicionar ProjectReference)
- Test: `backend/src/Ballast.Tests/Adapters/PostgresSQL/DbContextSeparationTests.cs`

**Interfaces:**
- Produces:
  - `Ballast.Adapters.PostgresSQL.Identity.BallastIdentityDbContext` — ctor `(DbContextOptions<BallastIdentityDbContext>)`, const `SchemaName = "identity"`, DbSets `RefreshTokens`, `PasswordResetCodes`, `EmailConfirmationTokens`, mais os DbSets herdados de `IdentityDbContext<ApplicationUser, ApplicationRole, Guid>` (`Users`, `Roles`, `UserRoles`, …).
  - `Ballast.Adapters.PostgresSQL.App.BallastAppDbContext` — ctor `(DbContextOptions<BallastAppDbContext>)`, const `SchemaName = "app"`, DbSets `PipelineProjects`, `ArtifactVersions`, `PipelineArtifacts`, `PipelineVersionFiles`, `PipelineInputDocuments`, `PipelineFinalArtifacts`, `PipelineHtmlPocs`, `StoredFiles`.
  - `Ballast.Adapters.PostgresSQL.BallastProviderSelection` (internal) — `static void Configure(DbContextOptionsBuilder options, IConfiguration configuration, string inMemorySuffix, string migrationsHistorySchema)`.

- [ ] **Step 1: Criar `BallastProviderSelection.cs`**

`backend/src/Ballast.Adapters.PostgresSQL/BallastProviderSelection.cs`:

```csharp
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace Ballast.Adapters.PostgresSQL;

/// <summary>
/// Escolha de provider compartilhada pelos dois DbContexts: EF InMemory quando
/// <c>Testing:UseInMemoryDatabase=true</c> (só E2E), PostgreSQL (Npgsql) caso contrário.
/// Cada context recebe um nome de banco InMemory próprio e uma tabela de histórico de
/// migrations própria, no seu schema — sem isso os dois disputariam o mesmo histórico.
/// </summary>
internal static class BallastProviderSelection
{
    private const string InMemoryDatabaseName = "ballast";
    private const string DefaultConnectionString = "Host=localhost;Port=5432;Database=ballast;Username=postgres;Password=postgres";

    /// <summary>
    /// Nome padrao da tabela de historico do EF Core, escrito literal de proposito:
    /// <c>HistoryRepository.DefaultTableName</c> NAO existe no EF Core 10.0.6 (verificado contra
    /// o assembly). Nao troque por uma constante do framework sem confirmar que ela existe.
    /// </summary>
    internal const string MigrationsHistoryTableName = "__EFMigrationsHistory";

    internal static bool UseInMemory(IConfiguration configuration) =>
        string.Equals(configuration["Testing:UseInMemoryDatabase"], "true", StringComparison.OrdinalIgnoreCase)
        || string.Equals(Environment.GetEnvironmentVariable("Testing__UseInMemoryDatabase"), "true", StringComparison.OrdinalIgnoreCase);

    internal static string ConnectionString(IConfiguration configuration) =>
        configuration.GetConnectionString("Default") ?? DefaultConnectionString;

    internal static void Configure(
        DbContextOptionsBuilder options,
        IConfiguration configuration,
        string inMemorySuffix,
        string migrationsHistorySchema)
    {
        if (UseInMemory(configuration))
        {
            // E2E: nome único por context E por factory, para que contexts e classes de teste
            // paralelas nunca compartilhem store.
            var dbName = configuration["Testing:InMemoryDatabaseName"] ?? InMemoryDatabaseName;
            options.UseInMemoryDatabase($"{dbName}-{inMemorySuffix}");
            return;
        }

        options.UseNpgsql(ConnectionString(configuration), npgsql =>
        {
            npgsql.MigrationsAssembly(typeof(BallastProviderSelection).Assembly.GetName().Name!);
            npgsql.MigrationsHistoryTable(MigrationsHistoryTableName, migrationsHistorySchema);
        });
    }
}
```

- [ ] **Step 2: Criar `Identity/BallastIdentityDbContext.cs`**

Os três blocos `builder.Entity<...>` são transplantados **literalmente** de `BallastDbContext.OnModelCreating` (linhas 35-66 do arquivo atual). Não reescreva de memória — copie.

```csharp
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Ballast.Domain.Entities.Identity;

namespace Ballast.Adapters.PostgresSQL.Identity;

/// <summary>
/// DbContext de autenticação: tabelas do ASP.NET Core Identity mais os tokens de auth
/// (refresh tokens, códigos de reset de senha, tokens de confirmação de e-mail).
/// Vive no schema <c>identity</c> do banco Ballast, ao lado — mas independente — do
/// <see cref="App.BallastAppDbContext"/>.
/// </summary>
public class BallastIdentityDbContext(DbContextOptions<BallastIdentityDbContext> options)
    : IdentityDbContext<ApplicationUser, ApplicationRole, Guid>(options)
{
    public const string SchemaName = "identity";

    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<PasswordResetCode> PasswordResetCodes => Set<PasswordResetCode>();
    public DbSet<EmailConfirmationToken> EmailConfirmationTokens => Set<EmailConfirmationToken>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.HasDefaultSchema(SchemaName);
        base.OnModelCreating(builder);

        builder.Entity<RefreshToken>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.TokenHash).HasMaxLength(64);
            e.Property(x => x.DeviceId).HasMaxLength(256);
            e.Property(x => x.DeviceName).HasMaxLength(256);
            e.Property(x => x.RememberMe).HasDefaultValue(true);
            e.HasIndex(x => new { x.UserId, x.Consumed });
            e.HasIndex(x => new { x.TokenHash, x.Consumed });
            e.HasIndex(x => x.ExpiresAtUtc);
            e.HasOne(x => x.Parent)
                .WithMany()
                .HasForeignKey(x => x.ParentTokenId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => x.ParentTokenId);
        });

        builder.Entity<PasswordResetCode>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.CodeHash).HasMaxLength(64);
            e.HasIndex(x => new { x.UserId, x.CodeHash });
            e.HasIndex(x => x.ExpiresAtUtc);
        });

        builder.Entity<EmailConfirmationToken>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.TokenHash).HasMaxLength(64);
            e.HasIndex(x => x.TokenHash);
            e.HasIndex(x => x.ExpiresAtUtc);
        });
    }
}
```

- [ ] **Step 3: Criar `App/BallastAppDbContext.cs`**

Os oito blocos `builder.Entity<...>` são transplantados **literalmente** de `BallastDbContext.OnModelCreating` (linhas 68-140 do arquivo atual). Copie, não reescreva.

```csharp
using Microsoft.EntityFrameworkCore;
using Ballast.Adapters.PostgresSQL.App.Storage;
using Ballast.Domain.Entities.Pipeline;

namespace Ballast.Adapters.PostgresSQL.App;

/// <summary>
/// DbContext do domínio de aplicação: projetos de pipeline, versões de artefato, artefatos,
/// documentos de entrada, artefatos finais, PoCs HTML e os bytes de arquivo em
/// <see cref="StoredFile"/>. Vive no schema <c>app</c>.
/// </summary>
/// <remarks>
/// INVARIANTE: nenhuma entidade deste context pode ter FK ou propriedade de navegação para uma
/// entidade de Identity. Referências a usuário (<c>CreatedByUserId</c>, <c>UpdatedByUserId</c>)
/// são <c>Guid?</c> sem navegação, resolvidas na camada de aplicação. É essa ausência de FK
/// cruzada que permite os dois contexts serem independentes; quebrá-la quebra a separação.
/// Garantido por <c>Ballast.Tests/Adapters/PostgresSQL/DbContextSeparationTests.cs</c>.
/// </remarks>
public class BallastAppDbContext(DbContextOptions<BallastAppDbContext> options) : DbContext(options)
{
    public const string SchemaName = "app";

    public DbSet<PipelineProject> PipelineProjects => Set<PipelineProject>();
    public DbSet<ArtifactVersion> ArtifactVersions => Set<ArtifactVersion>();
    public DbSet<PipelineArtifact> PipelineArtifacts => Set<PipelineArtifact>();
    public DbSet<PipelineVersionFile> PipelineVersionFiles => Set<PipelineVersionFile>();
    public DbSet<PipelineInputDocument> PipelineInputDocuments => Set<PipelineInputDocument>();
    public DbSet<PipelineFinalArtifact> PipelineFinalArtifacts => Set<PipelineFinalArtifact>();
    public DbSet<PipelineHtmlPoc> PipelineHtmlPocs => Set<PipelineHtmlPoc>();
    public DbSet<StoredFile> StoredFiles => Set<StoredFile>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.HasDefaultSchema(SchemaName);
        base.OnModelCreating(builder);

        builder.Entity<PipelineProject>(e =>
        {
            e.ToTable("PipelineProjects");
            e.HasKey(x => x.Id);
            e.Property(x => x.Name).HasMaxLength(256).IsRequired();
            e.Property(x => x.Description).HasMaxLength(4096);
            e.HasIndex(x => x.DeletedAtUtc);
            e.HasIndex(x => x.CreatedAtUtc);
        });

        builder.Entity<ArtifactVersion>(e =>
        {
            e.ToTable("ArtifactVersions");
            e.HasKey(x => x.Id);
            e.Property(x => x.ChangeSummary).HasMaxLength(4096);
            e.Property(x => x.PipelineError).HasMaxLength(4096);
            e.Property(x => x.PipelineStatus).HasConversion<string>().HasMaxLength(32);
            e.HasIndex(x => new { x.PipelineProjectId, x.VersionNumber });
            e.HasIndex(x => x.ParentVersionId);
        });

        builder.Entity<PipelineArtifact>(e =>
        {
            e.ToTable("PipelineArtifacts");
            e.HasKey(x => x.Id);
            e.Property(x => x.ArtifactType).HasMaxLength(128).IsRequired();
            e.Property(x => x.CreatedByAgent).HasMaxLength(128);
            // ContentJson can be large — leave as unbounded text.
            e.HasIndex(x => new { x.VersionId, x.ArtifactType });
        });

        builder.Entity<PipelineVersionFile>(e =>
        {
            e.ToTable("PipelineVersionFiles");
            e.HasKey(x => x.Id);
            e.Property(x => x.FileType).HasMaxLength(128).IsRequired();
            e.Property(x => x.StorageObjectPath).HasMaxLength(1024).IsRequired();
            e.Property(x => x.OriginalFileName).HasMaxLength(512);
            e.HasIndex(x => x.VersionId);
        });

        builder.Entity<PipelineInputDocument>(e =>
        {
            e.ToTable("PipelineInputDocuments");
            e.HasKey(x => x.Id);
            e.Property(x => x.OriginalFileName).HasMaxLength(512).IsRequired();
            e.Property(x => x.ContentType).HasMaxLength(256).IsRequired();
            e.Property(x => x.StorageObjectPath).HasMaxLength(1024).IsRequired();
            e.HasIndex(x => x.PipelineProjectId);
        });

        builder.Entity<PipelineFinalArtifact>(e =>
        {
            e.ToTable("PipelineFinalArtifacts");
            e.HasKey(x => x.Id);
            e.Property(x => x.OriginalFileName).HasMaxLength(512).IsRequired();
            e.Property(x => x.ContentType).HasMaxLength(256).IsRequired();
            e.Property(x => x.StorageObjectPath).HasMaxLength(1024).IsRequired();
            e.HasIndex(x => x.PipelineProjectId);
        });

        builder.Entity<PipelineHtmlPoc>(e =>
        {
            e.ToTable("PipelineHtmlPocs");
            e.HasKey(x => x.Id);
            e.Property(x => x.PocKind).HasConversion<string>().HasMaxLength(32);
            e.Property(x => x.OriginalFileName).HasMaxLength(512).IsRequired();
            e.Property(x => x.ContentType).HasMaxLength(256).IsRequired();
            e.Property(x => x.StorageObjectPath).HasMaxLength(1024).IsRequired();
            e.HasIndex(x => x.PipelineProjectId);
        });

        builder.Entity<StoredFile>(e =>
        {
            e.ToTable("StoredFiles");
            e.HasKey(x => x.ObjectPath);
            e.Property(x => x.ObjectPath).HasMaxLength(1024);
            e.Property(x => x.ContentType).HasMaxLength(256).IsRequired();
        });
    }
}
```

**Nota:** este arquivo referencia `Ballast.Adapters.PostgresSQL.App.Storage.StoredFile`, que só existirá na Task 2. Até lá, ajuste o `using` para o namespace atual `Ballast.Adapters.PostgresSQL.Storage` e corrija na Task 2 Step 4. A alternativa (mover `StoredFile` agora) espalharia a Task 2 para cá.

- [ ] **Step 4: Adicionar a ProjectReference ao projeto de testes unit**

Em `backend/src/Ballast.Tests/Ballast.Tests.csproj`, dentro do primeiro `<ItemGroup>`, após a linha do `Ballast.Adapters.LLM`:

```xml
    <ProjectReference Include="..\Ballast.Adapters.PostgresSQL\Ballast.Adapters.PostgresSQL.csproj" />
```

O projeto já referencia `Ballast.Adapters.LLM`, então referenciar um adapter é o padrão estabelecido. Npgsql e InMemory chegam transitivamente.

- [ ] **Step 5: Escrever os testes de separação (vão falhar)**

Criar `backend/src/Ballast.Tests/Adapters/PostgresSQL/DbContextSeparationTests.cs`:

```csharp
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Ballast.Adapters.PostgresSQL;
using Ballast.Adapters.PostgresSQL.App;
using Ballast.Adapters.PostgresSQL.Identity;

namespace Ballast.Tests.Adapters.PostgresSQL;

/// <summary>
/// Testes de arquitetura dos dois DbContexts. Constroem o modelo com o provider Npgsql — o que
/// NÃO abre conexão, só monta o modelo — para poder inspecionar metadados relacionais (schema,
/// tabela de histórico) que o provider InMemory não carrega.
/// </summary>
public class DbContextSeparationTests
{
    private const string FakeConnectionString =
        "Host=localhost;Port=5432;Database=ballast-test;Username=postgres;Password=postgres";

    private static BallastAppDbContext CreateAppContext() =>
        new(new DbContextOptionsBuilder<BallastAppDbContext>()
            .UseNpgsql(FakeConnectionString, npgsql =>
                npgsql.MigrationsHistoryTable(BallastProviderSelection.MigrationsHistoryTableName, BallastAppDbContext.SchemaName))
            .Options);

    private static BallastIdentityDbContext CreateIdentityContext() =>
        new(new DbContextOptionsBuilder<BallastIdentityDbContext>()
            .UseNpgsql(FakeConnectionString, npgsql =>
                npgsql.MigrationsHistoryTable(BallastProviderSelection.MigrationsHistoryTableName, BallastIdentityDbContext.SchemaName))
            .Options);

    [Fact]
    public void AppContext_HasNoIdentityEntityTypes_SoTheContextsStayIndependent()
    {
        using var db = CreateAppContext();

        var identityTypes = db.Model.GetEntityTypes()
            .Where(t => IsIdentityType(t.ClrType))
            .Select(t => t.ClrType.FullName)
            .ToList();

        Assert.Empty(identityTypes);
    }

    [Fact]
    public void Contexts_ShareNoEntityType()
    {
        using var appDb = CreateAppContext();
        using var identityDb = CreateIdentityContext();

        var appTypes = appDb.Model.GetEntityTypes().Select(t => t.ClrType).ToHashSet();
        var identityTypes = identityDb.Model.GetEntityTypes().Select(t => t.ClrType).ToHashSet();

        Assert.Empty(appTypes.Intersect(identityTypes).Select(t => t.FullName));
    }

    [Fact]
    public void AppContext_MapsEveryEntityToAppSchema()
    {
        using var db = CreateAppContext();

        var wrongSchema = db.Model.GetEntityTypes()
            .Select(t => new { t.ClrType.Name, Schema = t.GetSchema() ?? db.Model.GetDefaultSchema() })
            .Where(x => x.Schema != BallastAppDbContext.SchemaName)
            .Select(x => $"{x.Name} -> {x.Schema}")
            .ToList();

        Assert.Empty(wrongSchema);
    }

    [Fact]
    public void IdentityContext_MapsEveryEntityToIdentitySchema()
    {
        using var db = CreateIdentityContext();

        var wrongSchema = db.Model.GetEntityTypes()
            .Select(t => new { t.ClrType.Name, Schema = t.GetSchema() ?? db.Model.GetDefaultSchema() })
            .Where(x => x.Schema != BallastIdentityDbContext.SchemaName)
            .Select(x => $"{x.Name} -> {x.Schema}")
            .ToList();

        Assert.Empty(wrongSchema);
    }

    private static bool IsIdentityType(Type type) =>
        type.Namespace?.StartsWith("Ballast.Domain.Entities.Identity", StringComparison.Ordinal) == true
        || type.Namespace?.StartsWith("Microsoft.AspNetCore.Identity", StringComparison.Ordinal) == true;
}
```

- [ ] **Step 6: Rodar os testes e provar que eles mordem (mutation check)**

```bash
cd backend && dotnet test src/Ballast.Tests/ --filter "FullyQualifiedName~DbContextSeparationTests"
```

Esperado: **4 PASS**.

Um teste que passa de primeira não provou nada. Falsifique cada guarda antes de seguir:

**Mutação A — a invariante de FK cruzada.** Em `App/BallastAppDbContext.cs`, adicionar dentro do
bloco `builder.Entity<PipelineProject>`:

```csharp
            e.HasOne<Ballast.Domain.Entities.Identity.ApplicationUser>()
                .WithMany()
                .HasForeignKey(x => x.CreatedByUserId);
```

Rodar de novo. Esperado: `AppContext_HasNoIdentityEntityTypes_SoTheContextsStayIndependent` e
`Contexts_ShareNoEntityType` **FALHAM**. Reverter a mutação.

**Mutação B — os schemas.** Trocar `SchemaName = "app"` por `"public"` em `BallastAppDbContext`.
Rodar de novo. Esperado: `AppContext_MapsEveryEntityToAppSchema` **FALHA**. Reverter.

Se alguma mutação não derrubar o teste correspondente, o teste é decorativo — conserte-o antes de
prosseguir. Confirme com `git diff` que as duas mutações foram revertidas.

- [ ] **Step 7: Verificar o isolamento InMemory dos dois contexts**

`BallastProviderSelection` é `internal`. Primeiro dê acesso ao projeto de testes — em
`backend/src/Ballast.Adapters.PostgresSQL/Ballast.Adapters.PostgresSQL.csproj`, adicionar um
`<ItemGroup>` próprio:

```xml
  <ItemGroup>
    <InternalsVisibleTo Include="Ballast.Tests" />
  </ItemGroup>
```

Depois acrescentar este teste ao mesmo arquivo `DbContextSeparationTests.cs` (os `using`
necessários já estão no cabeçalho do Step 5):

```csharp
    [Fact]
    public void ProviderSelection_GivesEachContextItsOwnInMemoryDatabaseName()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Testing:UseInMemoryDatabase"] = "true",
                ["Testing:InMemoryDatabaseName"] = "ballast-test",
            })
            .Build();

        var identityOptions = new DbContextOptionsBuilder<BallastIdentityDbContext>();
        var appOptions = new DbContextOptionsBuilder<BallastAppDbContext>();

        BallastProviderSelection.Configure(identityOptions, configuration, "identity", BallastIdentityDbContext.SchemaName);
        BallastProviderSelection.Configure(appOptions, configuration, "app", BallastAppDbContext.SchemaName);

        var identityName = StoreNameOf(identityOptions.Options);
        var appName = StoreNameOf(appOptions.Options);

        Assert.Equal("ballast-test-identity", identityName);
        Assert.Equal("ballast-test-app", appName);
        Assert.NotEqual(identityName, appName);
    }

    private static string StoreNameOf(DbContextOptions options) =>
        options.FindExtension<Microsoft.EntityFrameworkCore.InMemory.Infrastructure.Internal.InMemoryOptionsExtension>()!
            .StoreName;
```

**Mutação:** em `BallastProviderSelection.Configure`, trocar `$"{dbName}-{inMemorySuffix}"` por
`dbName`. Rodar — o teste deve **FALHAR** nas duas primeiras asserções. Reverter.

- [ ] **Step 8: Rodar a suíte unit inteira**

```bash
cd backend && dotnet test src/Ballast.Tests/
```

Esperado: **166 verdes** (161 do baseline + 5 novos: 4 do Step 5 + 1 do Step 7).

- [ ] **Step 9: Verificar a tabela de histórico de migrations de cada context**

Este é o teste do modo de falha nº 1 do Review Focus: se os dois contexts caírem na mesma
`__EFMigrationsHistory`, cada startup vê as migrations do outro como desconhecidas. Nenhum teste
existente pega isso, porque os E2E rodam InMemory.

Acrescentar ao mesmo arquivo:

```csharp
    [Fact]
    public void EachContext_DeclaresItsOwnMigrationsHistoryTable()
    {
        using var identityDb = CreateIdentityContext();
        using var appDb = CreateAppContext();

        var identityOptions = RelationalOptionsExtension.Extract(identityDb.GetService<IDbContextOptions>());
        var appOptions = RelationalOptionsExtension.Extract(appDb.GetService<IDbContextOptions>());

        Assert.Equal("identity", identityOptions.MigrationsHistoryTableSchema);
        Assert.Equal("app", appOptions.MigrationsHistoryTableSchema);
        Assert.NotEqual(identityOptions.MigrationsHistoryTableSchema, appOptions.MigrationsHistoryTableSchema);

        Assert.Equal(BallastProviderSelection.MigrationsHistoryTableName, identityOptions.MigrationsHistoryTableName);
        Assert.Equal(BallastProviderSelection.MigrationsHistoryTableName, appOptions.MigrationsHistoryTableName);
    }
```

`RelationalOptionsExtension.Extract`, `MigrationsHistoryTableSchema` e `MigrationsHistoryTableName`
foram confirmados no assembly `Microsoft.EntityFrameworkCore.Relational` 10.0.x.

**Mutação:** nos helpers `CreateAppContext`/`CreateIdentityContext`, remover a chamada
`.MigrationsHistoryTable(...)`. Rodar — o teste deve **FALHAR** (schema volta a `null`). Reverter.

Rodar:

```bash
cd backend && dotnet test src/Ballast.Tests/ --filter "FullyQualifiedName~DbContextSeparationTests"
```

Esperado: **6 PASS**.

- [ ] **Step 10: Format e build**

```bash
cd backend && dotnet format backend.slnx --verify-no-changes && dotnet build backend.slnx
```

Esperado: sem diffs de formatação, build verde, **zero warnings novos**.

- [ ] **Step 11: Rodar a suíte unit completa e os E2E**

```bash
cd backend && dotnet test src/Ballast.Tests/ && dotnet test src/Ballast.Tests.E2E/
```

Esperado: **167 unit verdes** (161 + 6 novos) e **27 E2E verdes**. Os E2E ainda rodam no `BallastDbContext` antigo, intocado.

- [ ] **Step 12: Commit**

```bash
cd /Users/csilva/src/vai-que-cola/Ballast-Lane
git add backend/src/Ballast.Adapters.PostgresSQL/BallastProviderSelection.cs \
        backend/src/Ballast.Adapters.PostgresSQL/Identity/BallastIdentityDbContext.cs \
        backend/src/Ballast.Adapters.PostgresSQL/App/BallastAppDbContext.cs \
        backend/src/Ballast.Adapters.PostgresSQL/Ballast.Adapters.PostgresSQL.csproj \
        backend/src/Ballast.Tests/Ballast.Tests.csproj \
        backend/src/Ballast.Tests/Adapters/PostgresSQL/DbContextSeparationTests.cs
git commit -m "$(cat <<'MSG'
refactor(db): adicionar BallastIdentityDbContext e BallastAppDbContext

Cria os dois contexts separados por schema (identity/app) e o helper de
selecao de provider compartilhado. O BallastDbContext antigo segue em uso
ate a proxima etapa. Testes de arquitetura garantem a invariante de
ausencia de FK cruzada e o isolamento do banco InMemory por context.

Co-Authored-By: Claude Opus 5 (1M context) <noreply@anthropic.com>
MSG
)"
```

---

## Task 2: Mover as stores, trocar a DI e remover o context antigo

**Files:**
- Create: `backend/src/Ballast.Adapters.PostgresSQL/Identity/BallastIdentityDbContextFactory.cs`
- Create: `backend/src/Ballast.Adapters.PostgresSQL/App/BallastAppDbContextFactory.cs`
- Create: `backend/src/Ballast.Adapters.PostgresSQL/Identity/IdentityPersistenceModule.cs`
- Create: `backend/src/Ballast.Adapters.PostgresSQL/App/AppPersistenceModule.cs`
- Move: 5 stores para `Identity/Stores/`, `IdentitySeed.cs` para `Identity/`
- Move: 5 stores para `App/Stores/`, `StoredFile.cs` + `StorageService.cs` para `App/Storage/`
- Modify: `backend/src/Ballast.Adapters.PostgresSQL/BallastPersistenceModule.cs`
- Modify: `backend/src/Ballast.Adapters.PostgresSQL/App/BallastAppDbContext.cs` (using do StoredFile)
- Modify: `backend/src/Ballast.Adapters.PostgresSQL/Ballast.Adapters.PostgresSQL.csproj`
- Modify: `backend/src/Ballast.Api/BallastProgramSetup.cs` (usings)
- Delete: `BallastDbContext.cs`, `BallastDbContextFactory.cs`, `IdentityAdapterModule.cs`, `Migrations/`

**Interfaces:**
- Consumes: `BallastIdentityDbContext`, `BallastAppDbContext`, `BallastProviderSelection.Configure` (Task 1).
- Produces:
  - `Ballast.Adapters.PostgresSQL.IdentityPersistenceModule.AddBallastIdentityPersistence(IServiceCollection, IConfiguration)` e `.AddBallastIdentity(IServiceCollection, IConfiguration)`
  - `Ballast.Adapters.PostgresSQL.AppPersistenceModule.AddBallastAppPersistence(IServiceCollection, IConfiguration)`
  - `Ballast.Adapters.PostgresSQL.Identity.IdentitySeed.SeedAsync(IServiceProvider, CancellationToken)` — assinatura inalterada, namespace novo.

- [ ] **Step 1: Mover os arquivos de Identity com `git mv`**

```bash
cd backend/src/Ballast.Adapters.PostgresSQL
mkdir -p Identity/Stores App/Stores App/Storage
git mv Identity/RefreshTokenStore.cs           Identity/Stores/
git mv Identity/PasswordResetCodeStore.cs      Identity/Stores/
git mv Identity/EmailConfirmationTokenStore.cs Identity/Stores/
git mv Identity/UserRevocationCheck.cs         Identity/Stores/
git mv Identity/UsersWithRolesPageQuery.cs     Identity/Stores/
git mv IdentitySeed.cs                         Identity/
```

- [ ] **Step 2: Mover os arquivos de App com `git mv`**

```bash
cd backend/src/Ballast.Adapters.PostgresSQL
git mv Pipeline/PipelineProjectStore.cs        App/Stores/
git mv Pipeline/PipelineExecutionStore.cs      App/Stores/
git mv Pipeline/PipelineInputDocumentStore.cs  App/Stores/
git mv Pipeline/PipelineFinalArtifactStore.cs  App/Stores/
git mv Pipeline/PipelineHtmlPocStore.cs        App/Stores/
git mv Storage/StoredFile.cs                   App/Storage/
git mv Storage/StorageService.cs               App/Storage/
rmdir Pipeline Storage
```

- [ ] **Step 3: Atualizar namespace e tipo de context nas 5 stores de Identity**

Em cada arquivo de `Identity/Stores/`:
- `namespace Ballast.Adapters.PostgresSQL.Identity;` → `namespace Ballast.Adapters.PostgresSQL.Identity.Stores;`
- `BallastDbContext db` → `BallastIdentityDbContext db`
- adicionar `using Ballast.Adapters.PostgresSQL.Identity;`

```bash
cd backend/src/Ballast.Adapters.PostgresSQL/Identity/Stores
sed -i '' 's/^namespace Ballast\.Adapters\.PostgresSQL\.Identity;$/namespace Ballast.Adapters.PostgresSQL.Identity.Stores;/' *.cs
sed -i '' 's/BallastDbContext db/BallastIdentityDbContext db/g' *.cs
```

O `using Ballast.Adapters.PostgresSQL.Identity;` (necessário para o tipo do context) **não** é
inserido por `sed` — adicione-o à mão no topo de cada um dos 5 arquivos, junto dos outros `using`,
mantendo a ordem do repo (`Microsoft.*` primeiro, depois `Ballast.*`). Um `sed` que insere depois
da declaração de `namespace` gera C# válido mas destoa do estilo do repo e o `dotnet format` não
reordena isso sozinho.

Confira o resultado antes de seguir:

```bash
cd backend/src/Ballast.Adapters.PostgresSQL/Identity/Stores
grep -c "BallastDbContext" *.cs          # esperado: 0 em todos
grep -l "BallastIdentityDbContext db" *.cs   # esperado: os 5 arquivos
```

`UserRevocationCheck.cs` tem **duas** classes (`UserRevocationCheck` e `PasswordResetStatusChecker`),
ambas com o parâmetro — o `sed` com `/g` troca as duas, mas confirme.

- [ ] **Step 4: Atualizar namespace e tipo de context nas stores de App**

Em `App/Stores/*.cs`: `namespace Ballast.Adapters.PostgresSQL.Pipeline;` → `namespace Ballast.Adapters.PostgresSQL.App.Stores;`, `BallastDbContext db` → `BallastAppDbContext db`, e `using Ballast.Adapters.PostgresSQL.App;` no topo.

Em `App/Storage/StoredFile.cs` e `App/Storage/StorageService.cs`: `namespace Ballast.Adapters.PostgresSQL.Storage;` → `namespace Ballast.Adapters.PostgresSQL.App.Storage;`; em `StorageService.cs` também `BallastDbContext db` → `BallastAppDbContext db` e `using Ballast.Adapters.PostgresSQL.App;`.

Em `App/BallastAppDbContext.cs`, corrigir o `using` deixado pendente na Task 1 Step 3:
`using Ballast.Adapters.PostgresSQL.Storage;` → `using Ballast.Adapters.PostgresSQL.App.Storage;`

- [ ] **Step 5: Criar `Identity/BallastIdentityDbContextFactory.cs`**

```csharp
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace Ballast.Adapters.PostgresSQL.Identity;

/// <summary>
/// Design-time factory para <c>dotnet ef --context BallastIdentityDbContext</c>, sem hospedar a app.
/// </summary>
public sealed class BallastIdentityDbContextFactory : IDesignTimeDbContextFactory<BallastIdentityDbContext>
{
    private const string DefaultConnectionString = "Host=localhost;Port=5432;Database=ballast;Username=postgres;Password=postgres";

    public BallastIdentityDbContext CreateDbContext(string[] args)
    {
        var basePath = Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), "../Ballast.Api"));
        if (!Directory.Exists(basePath))
            basePath = Directory.GetCurrentDirectory();

        var configuration = new ConfigurationBuilder()
            .SetBasePath(basePath)
            .AddJsonFile("appsettings.json", optional: true)
            .AddJsonFile("appsettings.Development.json", optional: true)
            .AddEnvironmentVariables()
            .Build();

        var conn = configuration.GetConnectionString("Default") ?? DefaultConnectionString;
        var options = new DbContextOptionsBuilder<BallastIdentityDbContext>()
            .UseNpgsql(conn, npgsql =>
            {
                npgsql.MigrationsAssembly(typeof(BallastIdentityDbContext).Assembly.GetName().Name!);
                npgsql.MigrationsHistoryTable(BallastProviderSelection.MigrationsHistoryTableName, BallastIdentityDbContext.SchemaName);
            })
            .Options;

        return new BallastIdentityDbContext(options);
    }
}
```

- [ ] **Step 6: Criar `App/BallastAppDbContextFactory.cs`**

Idêntico ao Step 5, trocando `BallastIdentityDbContext` por `BallastAppDbContext` e o namespace por `Ballast.Adapters.PostgresSQL.App`:

```csharp
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace Ballast.Adapters.PostgresSQL.App;

/// <summary>
/// Design-time factory para <c>dotnet ef --context BallastAppDbContext</c>, sem hospedar a app.
/// </summary>
public sealed class BallastAppDbContextFactory : IDesignTimeDbContextFactory<BallastAppDbContext>
{
    private const string DefaultConnectionString = "Host=localhost;Port=5432;Database=ballast;Username=postgres;Password=postgres";

    public BallastAppDbContext CreateDbContext(string[] args)
    {
        var basePath = Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), "../Ballast.Api"));
        if (!Directory.Exists(basePath))
            basePath = Directory.GetCurrentDirectory();

        var configuration = new ConfigurationBuilder()
            .SetBasePath(basePath)
            .AddJsonFile("appsettings.json", optional: true)
            .AddJsonFile("appsettings.Development.json", optional: true)
            .AddEnvironmentVariables()
            .Build();

        var conn = configuration.GetConnectionString("Default") ?? DefaultConnectionString;
        var options = new DbContextOptionsBuilder<BallastAppDbContext>()
            .UseNpgsql(conn, npgsql =>
            {
                npgsql.MigrationsAssembly(typeof(BallastAppDbContext).Assembly.GetName().Name!);
                npgsql.MigrationsHistoryTable(BallastProviderSelection.MigrationsHistoryTableName, BallastAppDbContext.SchemaName);
            })
            .Options;

        return new BallastAppDbContext(options);
    }
}
```

- [ ] **Step 7: Criar `Identity/IdentityPersistenceModule.cs`**

Absorve o `IdentityAdapterModule.cs` atual. **Namespace raiz de propósito** (ver "Convenção de namespace deliberada"). O corpo de `AddBallastIdentity`, `ConfigureIdentity` e `ConfigurePasswordHasher` é copiado literalmente do `IdentityAdapterModule.cs` atual.

```csharp
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Ballast.Adapters.PostgresSQL.Identity;
using Ballast.Adapters.PostgresSQL.Identity.Stores;
using Ballast.Application.Interfaces.Auth;
using Ballast.Application.Services.Auth;
using Ballast.Application.Services.Jwt.Interfaces;
using Ballast.Application.UserCases.Users.ListUsers;
using Ballast.Domain.Entities.Identity;

namespace Ballast.Adapters.PostgresSQL;

/// <summary>
/// Registra o <see cref="Identity.BallastIdentityDbContext"/>, as stores de auth e o
/// ASP.NET Core Identity. Schema <c>identity</c>.
/// </summary>
public static class IdentityPersistenceModule
{
    public static IServiceCollection AddBallastIdentityPersistence(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<BallastIdentityDbContext>(options =>
            BallastProviderSelection.Configure(options, configuration, "identity", BallastIdentityDbContext.SchemaName));

        services.AddScoped<IRefreshTokenStore, RefreshTokenStore>();
        services.AddScoped<IPasswordResetCodeStore, PasswordResetCodeStore>();
        services.AddScoped<IEmailConfirmationTokenStore, EmailConfirmationTokenStore>();
        services.AddScoped<IUserRevocationCheck, UserRevocationCheck>();
        services.AddScoped<IPasswordResetStatusChecker, PasswordResetStatusChecker>();
        services.AddScoped<IUsersWithRolesPageQuery, UsersWithRolesPageQuery>();

        return services;
    }

    public static IServiceCollection AddBallastIdentity(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddIdentityCore<ApplicationUser>(ConfigureIdentity)
            .AddRoles<ApplicationRole>()
            .AddEntityFrameworkStores<BallastIdentityDbContext>()
            .AddDefaultTokenProviders()
            .AddSignInManager();
        services.Configure<PasswordHasherOptions>(ConfigurePasswordHasher);

        return services;
    }

    private static void ConfigureIdentity(IdentityOptions options)
    {
        options.Password.RequireDigit = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireNonAlphanumeric = true;
        options.Password.RequiredLength = 8;
        options.User.RequireUniqueEmail = true;
        options.User.AllowedUserNameCharacters = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789-._@+ ";
        options.Lockout.AllowedForNewUsers = true;
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
    }

    /// <summary>PBKDF2-SHA512 / 600k iterations (OWASP 2025 minimum).</summary>
    private static void ConfigurePasswordHasher(PasswordHasherOptions options)
    {
        options.CompatibilityMode = PasswordHasherCompatibilityMode.IdentityV3;
        options.IterationCount = 600_000;
    }
}
```

- [ ] **Step 8: Criar `App/AppPersistenceModule.cs`**

```csharp
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Ballast.Adapters.PostgresSQL.App;
using Ballast.Adapters.PostgresSQL.App.Stores;
using Ballast.Adapters.PostgresSQL.App.Storage;
using Ballast.Application.Interfaces.Pipeline;
using Ballast.Application.Interfaces.Storage;

namespace Ballast.Adapters.PostgresSQL;

/// <summary>
/// Registra o <see cref="App.BallastAppDbContext"/> e as stores de pipeline e storage.
/// Schema <c>app</c>.
/// </summary>
public static class AppPersistenceModule
{
    public static IServiceCollection AddBallastAppPersistence(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<BallastAppDbContext>(options =>
            BallastProviderSelection.Configure(options, configuration, "app", BallastAppDbContext.SchemaName));

        services.AddScoped<IPipelineProjectStore, PipelineProjectStore>();
        services.AddScoped<IPipelineExecutionStore, PipelineExecutionStore>();
        services.AddScoped<IPipelineInputDocumentStore, PipelineInputDocumentStore>();
        services.AddScoped<IPipelineFinalArtifactStore, PipelineFinalArtifactStore>();
        services.AddScoped<IPipelineHtmlPocStore, PipelineHtmlPocStore>();
        services.AddScoped<IStorageService, StorageService>();

        return services;
    }
}
```

- [ ] **Step 9: Reescrever `BallastPersistenceModule.cs` como composição**

Substituir o conteúdo inteiro por:

```csharp
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Ballast.Adapters.PostgresSQL;

/// <summary>
/// Ponto de entrada único de persistência: compõe os dois contexts independentes.
/// Identity (schema <c>identity</c>) e aplicação (schema <c>app</c>) compartilham o banco e a
/// connection string, mas não compartilham modelo, migrations nem entidades.
/// </summary>
public static class BallastPersistenceModule
{
    public static IServiceCollection AddBallastPersistence(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddBallastIdentityPersistence(configuration);
        services.AddBallastAppPersistence(configuration);

        return services;
    }
}
```

- [ ] **Step 10: Remover os arquivos obsoletos**

```bash
cd backend/src/Ballast.Adapters.PostgresSQL
git rm BallastDbContext.cs BallastDbContextFactory.cs IdentityAdapterModule.cs
git rm -r Migrations
```

E remover do `.csproj` a entrada agora órfã:

```xml
  <ItemGroup>
    <Folder Include="Migrations\" />
  </ItemGroup>
```

- [ ] **Step 11: Atualizar os `using` de `BallastProgramSetup.cs`**

Em `backend/src/Ballast.Api/BallastProgramSetup.cs`, trocar `using Ballast.Adapters.PostgresSQL;` por:

```csharp
using Ballast.Adapters.PostgresSQL.App;
using Ballast.Adapters.PostgresSQL.Identity;
```

`RunSeedOnStartupAsync` ainda referencia `BallastDbContext` e não vai compilar — isso é corrigido na Task 4. Para manter o build verde **nesta** task, aplique já a versão final do método (o mesmo código da Task 4 Step 1):

```csharp
    /// <summary>Applies pending EF Core migrations (PostgreSQL only) to both contexts, then runs the identity seed (both idempotent).</summary>
    internal static async Task RunSeedOnStartupAsync(WebApplication app)
    {
        using var scope = app.Services.CreateScope();

        // On a real relational provider (PostgreSQL) auto-apply migrations so the schema exists before seeding.
        // On the E2E InMemory provider Migrate() throws, so skip it — InMemory materializes the model directly.
        var identityDb = scope.ServiceProvider.GetRequiredService<BallastIdentityDbContext>();
        if (identityDb.Database.IsRelational())
            await identityDb.Database.MigrateAsync();

        var appDb = scope.ServiceProvider.GetRequiredService<BallastAppDbContext>();
        if (appDb.Database.IsRelational())
            await appDb.Database.MigrateAsync();

        await IdentitySeed.SeedAsync(scope.ServiceProvider);
    }
```

Task 4 fica então reduzida a verificar esse comportamento — mantida separada porque é ali que a verificação relacional acontece.

- [ ] **Step 12: Atualizar o namespace do `IdentitySeed.cs`**

`namespace Ballast.Adapters.PostgresSQL;` → `namespace Ballast.Adapters.PostgresSQL.Identity;`

Nenhuma outra linha do arquivo muda.

- [ ] **Step 13: Format e build**

```bash
cd backend && dotnet format backend.slnx && dotnet build backend.slnx
```

Esperado: build verde, **zero warnings novos**. Confira em particular warnings de `<see cref=...>` quebrado — as docstrings movidas usam crefs relativos que podem deixar de resolver com o namespace novo.

- [ ] **Step 14: Rodar as duas suítes**

```bash
cd backend && dotnet test src/Ballast.Tests/ && dotnet test src/Ballast.Tests.E2E/
```

Esperado: **167 unit verdes** e **27 E2E verdes**. Nenhum arquivo de teste existente foi editado — é isso que prova que o split preservou o comportamento. Se você precisou editar um teste existente para passar, pare e reporte: algo vazou.

- [ ] **Step 15: Commit**

```bash
cd /Users/csilva/src/vai-que-cola/Ballast-Lane
git add -A backend/src
git commit -m "$(cat <<'MSG'
refactor(db): mover stores e DI para os dois contexts e remover BallastDbContext

As 11 stores passam a receber BallastIdentityDbContext ou BallastAppDbContext;
nenhum corpo de metodo mudou. IdentityAdapterModule foi absorvido por
IdentityPersistenceModule e BallastPersistenceModule virou composicao dos dois
modulos, mantendo BallastApiModule inalterado. Migrations antigas removidas —
as novas sao geradas na etapa seguinte.

Co-Authored-By: Claude Opus 5 (1M context) <noreply@anthropic.com>
MSG
)"
```

---

## Task 3: Gerar as migrations por context

**Files:**
- Create: `backend/src/Ballast.Adapters.PostgresSQL/Identity/Migrations/*` (gerado)
- Create: `backend/src/Ballast.Adapters.PostgresSQL/App/Migrations/*` (gerado)

**Interfaces:**
- Consumes: os dois design-time factories da Task 2.

- [ ] **Step 1: Subir um Postgres limpo**

O `dotnet ef migrations add` não precisa de banco, mas o Step 4 precisa. Zere agora:

```bash
cd backend && docker compose down -v && docker compose up -d
```

`docker-compose.yml` expõe o Postgres em **host 5433 → container 5432**, db/user/pass `ballast`/`postgres`/`postgres`.

- [ ] **Step 2: Gerar a migration de Identity**

```bash
cd backend
dotnet ef migrations add InitialCreate \
  --project src/Ballast.Adapters.PostgresSQL \
  --startup-project src/Ballast.Api \
  --context BallastIdentityDbContext \
  --output-dir Identity/Migrations
```

Com dois `IDesignTimeDbContextFactory<>` no assembly, `--context` passa a ser obrigatório em todo comando `dotnet ef`.

- [ ] **Step 3: Gerar a migration de App**

```bash
cd backend
dotnet ef migrations add InitialCreate \
  --project src/Ballast.Adapters.PostgresSQL \
  --startup-project src/Ballast.Api \
  --context BallastAppDbContext \
  --output-dir App/Migrations
```

- [ ] **Step 4: Revisar os dois arquivos gerados**

Abrir `Identity/Migrations/*_InitialCreate.cs` e `App/Migrations/*_InitialCreate.cs` e confirmar, em cada um:

1. A primeira operação é `migrationBuilder.EnsureSchema(name: "identity")` / `EnsureSchema(name: "app")`.
2. **Todo** `CreateTable` tem `schema: "identity"` / `schema: "app"`.
3. A migration de Identity contém as tabelas `AspNet*` + `RefreshTokens` + `PasswordResetCodes` + `EmailConfirmationTokens`, e **nenhuma** tabela de pipeline.
4. A migration de App contém as 8 tabelas de pipeline/storage e **nenhuma** tabela `AspNet*`.
5. Nenhuma `ForeignKey` entre as duas migrations.

Se algum `CreateTable` saiu sem schema, o `HasDefaultSchema` não pegou — pare e reporte antes de aplicar.

- [ ] **Step 5: Aplicar as duas migrations**

```bash
cd backend
dotnet ef database update --project src/Ballast.Adapters.PostgresSQL --startup-project src/Ballast.Api --context BallastIdentityDbContext
dotnet ef database update --project src/Ballast.Adapters.PostgresSQL --startup-project src/Ballast.Api --context BallastAppDbContext
```

Esperado: as duas aplicam sem erro. Se a segunda reclamar de migration desconhecida ou já aplicada, as duas histories colidiram — é exatamente o modo de falha nº 1 do Review Focus. Confira o `MigrationsHistoryTable` dos factories e do `BallastProviderSelection`.

- [ ] **Step 6: Confirmar as duas tabelas de histórico**

```bash
docker exec -i ballast-postgres psql -U postgres -d ballast -c "\dt identity.*" \
  -c "\dt app.*" \
  -c "SELECT 'identity' AS schema, * FROM identity.\"__EFMigrationsHistory\" UNION ALL SELECT 'app', * FROM app.\"__EFMigrationsHistory\";"
```

Esperado: as tabelas listadas em cada schema, e **uma linha em cada** history, com o mesmo nome de migration (`..._InitialCreate`) mas em schemas distintos.

- [ ] **Step 7: Format, build e testes**

```bash
cd backend && dotnet format backend.slnx && dotnet build backend.slnx && dotnet test src/Ballast.Tests/ && dotnet test src/Ballast.Tests.E2E/
```

Esperado: **167 unit verdes**, **27 E2E verdes**, zero warnings novos. Arquivos gerados pelo EF às vezes destoam do `dotnet format` — rodar o format antes do commit resolve.

- [ ] **Step 8: Commit**

```bash
cd /Users/csilva/src/vai-que-cola/Ballast-Lane
git add backend/src/Ballast.Adapters.PostgresSQL/Identity/Migrations \
        backend/src/Ballast.Adapters.PostgresSQL/App/Migrations
git commit -m "$(cat <<'MSG'
refactor(db): gerar migrations por context nos schemas identity e app

Duas InitialCreate limpas, uma por context, cada uma com sua propria
__EFMigrationsHistory no seu schema. Bancos locais existentes precisam de
docker compose down -v.

Co-Authored-By: Claude Opus 5 (1M context) <noreply@anthropic.com>
MSG
)"
```

---

## Task 4: Verificar a migração dos dois contexts no startup

O código já foi escrito na Task 2 Step 11 (para não quebrar o build). Esta task é a **verificação** dele contra o banco real, que nenhum teste automatizado cobre.

**Files:**
- Verify: `backend/src/Ballast.Api/BallastProgramSetup.cs:71-88`

- [ ] **Step 1: Zerar o banco para forçar o caminho de migration no startup**

```bash
cd backend && docker compose down -v && docker compose up -d
```

- [ ] **Step 2: Confirmar que o banco está vazio**

```bash
docker exec -i ballast-postgres psql -U postgres -d ballast -c "\dn" -c "\dt *.*"
```

Esperado: só os schemas `public` e os internos do Postgres; nenhuma tabela da aplicação.

- [ ] **Step 3: Apontar a connection string para a porta 5433 (se ainda não estiver)**

```bash
cd backend
dotnet user-secrets set "ConnectionStrings:Default" "Host=localhost;Port=5433;Database=ballast;Username=postgres;Password=postgres" --project src/Ballast.Api
```

- [ ] **Step 4: Subir a API e deixar o startup criar tudo**

```bash
cd backend && dotnet run --project src/Ballast.Api
```

Esperado: sobe sem exceção. Deixe rodando para a Task 5.

- [ ] **Step 5: Confirmar que o startup criou os dois schemas**

Em outro terminal:

```bash
docker exec -i ballast-postgres psql -U postgres -d ballast -c "\dn"
```

Esperado: `identity` e `app` presentes. Isso prova que os dois `MigrateAsync` rodaram, na ordem, a partir de um banco zerado.

- [ ] **Step 6: Commit (só se algo precisou ser ajustado)**

Se o Step 4 falhou e você corrigiu `BallastProgramSetup.cs`:

```bash
cd /Users/csilva/src/vai-que-cola/Ballast-Lane
git add backend/src/Ballast.Api/BallastProgramSetup.cs
git commit -m "$(cat <<'MSG'
fix(api): corrigir a migracao dos dois contexts no startup

Co-Authored-By: Claude Opus 5 (1M context) <noreply@anthropic.com>
MSG
)"
```

Se o Step 4 passou de primeira, não há commit nesta task — registre "startup verificado contra banco zerado" no resumo do PR.

---

## Task 5: Verificação manual do caminho relacional

Os E2E rodam InMemory e **não exercitam schema nem migration**. Estes 6 pontos são a única cobertura do caminho relacional. Com a API da Task 4 ainda rodando:

- [ ] **Step 1: Schemas existem**

```bash
docker exec -i ballast-postgres psql -U postgres -d ballast -c "\dn"
```

Esperado: `identity` e `app` na lista.

- [ ] **Step 2: Duas tabelas de histórico, uma linha cada**

```bash
docker exec -i ballast-postgres psql -U postgres -d ballast \
  -c "SELECT 'identity' AS schema, \"MigrationId\" FROM identity.\"__EFMigrationsHistory\"
      UNION ALL
      SELECT 'app', \"MigrationId\" FROM app.\"__EFMigrationsHistory\";"
```

Esperado: exatamente 2 linhas, uma por schema.

- [ ] **Step 3: Tabelas nos schemas certos**

```bash
docker exec -i ballast-postgres psql -U postgres -d ballast -c "\dt identity.*" -c "\dt app.*"
```

Esperado em `identity`: `AspNetUsers`, `AspNetRoles`, `AspNetUserRoles`, `AspNetUserClaims`, `AspNetUserLogins`, `AspNetUserTokens`, `AspNetRoleClaims`, `RefreshTokens`, `PasswordResetCodes`, `EmailConfirmationTokens`, `__EFMigrationsHistory`.

Esperado em `app`: `PipelineProjects`, `ArtifactVersions`, `PipelineArtifacts`, `PipelineVersionFiles`, `PipelineInputDocuments`, `PipelineFinalArtifacts`, `PipelineHtmlPocs`, `StoredFiles`, `__EFMigrationsHistory`.

- [ ] **Step 4: Nenhuma tabela de negócio remanescente em `public`**

```bash
docker exec -i ballast-postgres psql -U postgres -d ballast -c "\dt public.*"
```

Esperado: **"Did not find any relation"**. Qualquer tabela aqui é resíduo de um banco não zerado — o modo de falha nº 5 do Review Focus. Rode `docker compose down -v` e repita a Task 4.

- [ ] **Step 5: Seed criou os dois usuários**

```bash
docker exec -i ballast-postgres psql -U postgres -d ballast \
  -c "SELECT \"Email\", \"EmailConfirmed\" FROM identity.\"AspNetUsers\" ORDER BY \"Email\";"
```

Esperado: `admin@admin.com` e `client@client.com`, ambos com `EmailConfirmed = t`.

- [ ] **Step 6: Login funciona ponta a ponta**

```bash
curl -s -X POST http://localhost:5017/v1/ballast/auth/login \
  -H "Content-Type: application/json" \
  -d '{"email":"admin@admin.com","password":"Admin@123"}' | head -c 400
```

Esperado: JSON com `data.accessToken` preenchido. Isso exercita `UserManager` → `BallastIdentityDbContext` → schema `identity` contra o Postgres real.

- [ ] **Step 7: Registrar o resultado**

Anotar os 6 pontos como confirmados no resumo do PR. Derrubar a API e o compose se quiser.

---

## Task 6: Atualizar a documentação

**Files:**
- Modify: `CLAUDE.md`

- [ ] **Step 1: Atualizar o bullet `State` (Project Overview)**

Trocar "todo o domínio num único `BallastDbContext`" pela descrição dos dois contexts. Texto sugerido:

> **State**: **All state is persisted to PostgreSQL** (Npgsql + EF Core) and survives restart, split across **two DbContexts sharing one database**: `BallastIdentityDbContext` (schema `identity` — ASP.NET Core Identity tables plus refresh tokens, password reset codes and email confirmation tokens) and `BallastAppDbContext` (schema `app` — projects, artifact versions, per-step artifacts, input documents, final artifacts, HTML PoCs, and file bytes in `StoredFiles`). Each has its own `__EFMigrationsHistory` in its own schema and its own migrations folder. There is no FK between the two; audit columns (`CreatedByUserId`/`UpdatedByUserId`) are plain `Guid?` with no navigation. The pipeline runs synchronously within the request scope, so its EF stores are scoped. The EF **InMemory** provider is used only for E2E tests, with a separate in-memory database name per context.

- [ ] **Step 2: Atualizar o bullet `Auth`**

Trocar as menções a `BallastDbContext` por `BallastIdentityDbContext`, e a descrição da seleção de provider — que agora vive em `BallastProviderSelection.cs` e é aplicada pelos dois módulos (`IdentityPersistenceModule.AddBallastIdentityPersistence` e `AppPersistenceModule.AddBallastAppPersistence`), compostos por `BallastPersistenceModule.AddBallastPersistence`. Mencionar que `AddBallastIdentity` usa `.AddEntityFrameworkStores<BallastIdentityDbContext>()`.

- [ ] **Step 3: Atualizar a seção `Auth database (PostgreSQL)`**

Substituir os dois comandos `dotnet ef` pelos quatro novos:

````markdown
# Migrations auto-apply on API startup. To apply manually (one command per context):
dotnet ef database update --project src/Ballast.Adapters.PostgresSQL --startup-project src/Ballast.Api --context BallastIdentityDbContext
dotnet ef database update --project src/Ballast.Adapters.PostgresSQL --startup-project src/Ballast.Api --context BallastAppDbContext

# Add a new migration (--context is mandatory — there are two design-time factories):
dotnet ef migrations add <Name> --project src/Ballast.Adapters.PostgresSQL --startup-project src/Ballast.Api --context BallastIdentityDbContext --output-dir Identity/Migrations
dotnet ef migrations add <Name> --project src/Ballast.Adapters.PostgresSQL --startup-project src/Ballast.Api --context BallastAppDbContext --output-dir App/Migrations
````

- [ ] **Step 4: Atualizar o diagrama de Architecture**

A linha do adapter passa a:

```
Ballast.Adapters.PostgresSQL → EF Core: two DbContexts on one database — BallastIdentityDbContext (schema identity) + BallastAppDbContext (schema app), each with its own stores and migrations
```

- [ ] **Step 5: Atualizar a tabela do Agent Pipeline**

A frase acima da tabela diz "Each step writes a `BallastPipelineArtifact` with JSON/HTML content to PostgreSQL (`BallastDbContext`)". Trocar `BallastDbContext` por `BallastAppDbContext`.

- [ ] **Step 6: Atualizar `Key Files`**

A linha do adapter passa a:

```
- `backend/src/Ballast.Adapters.PostgresSQL/` — EF: `Identity/` (context + stores + migrations + seed) e `App/` (context + stores + storage + migrations), com `BallastProviderSelection.cs` escolhendo Npgsql vs InMemory
```

- [ ] **Step 7: Conferir que não sobrou menção ao context antigo**

```bash
cd /Users/csilva/src/vai-que-cola/Ballast-Lane && grep -rn "BallastDbContext" --include="*.md" . ; grep -rn "BallastDbContext" --include="*.cs" backend/src | grep -v "/obj/"
```

Esperado: **nenhuma saída** de ambos, exceto o spec em `docs/superpowers/specs/`, que descreve o estado anterior de propósito.

- [ ] **Step 8: Commit**

```bash
cd /Users/csilva/src/vai-que-cola/Ballast-Lane
git add CLAUDE.md
git commit -m "$(cat <<'MSG'
docs: atualizar CLAUDE.md para os dois DbContexts

Co-Authored-By: Claude Opus 5 (1M context) <noreply@anthropic.com>
MSG
)"
```

---

## Verificação final

- [ ] **Rodar o pipeline completo**

```bash
cd backend
dotnet format backend.slnx --verify-no-changes
dotnet build backend.slnx
dotnet test src/Ballast.Tests/
dotnet test src/Ballast.Tests.E2E/
```

Esperado: format sem diffs, build verde sem warnings novos, **167 unit** e **27 E2E** verdes.

- [ ] **Checklist de done do spec**

- [ ] Os quatro comandos acima verdes, com 167 unit (161 baseline + 6 novos) e 27 E2E.
- [ ] Verificação manual do caminho relacional concluída (Task 5, 6 pontos).
- [ ] `BallastDbContext`, `BallastDbContextFactory` e `IdentityAdapterModule` não existem mais (Task 6 Step 7).
- [ ] Nenhuma FK cross-context; invariante documentada em `BallastAppDbContext` e garantida por teste.
- [ ] `CLAUDE.md` atualizado.
- [ ] Sem warnings novos, sem warnings silenciados, sem segredos commitados.
- [ ] Resumo do PR avisa que bancos locais precisam de `docker compose down -v`.

## Backlog gerado (fora de escopo, não fazer neste PR)

- As docstrings de `RefreshTokenStore`, `PasswordResetCodeStore` e `EmailConfirmationTokenStore` dizem "EF-over-InMemory", o que é falso desde a migração para PostgreSQL. Corrigir num PR de docs próprio — o spec proíbe editar essas stores além do tipo do construtor, e misturar as duas coisas esconderia o refactor.
