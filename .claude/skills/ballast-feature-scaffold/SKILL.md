---
name: ballast-feature-scaffold
description: Use ao adicionar uma nova feature/entidade no backend do Ballast (um recurso CRUD, um novo use case, um vertical slice) para não esquecer nenhuma camada. Enumera todas as camadas hexagonais a tocar — Domain → Application (use case + porta + validator) → PostgresSQL (EF store + migration) → API (controller + auth) → testes — com as convenções de arquivo reais deste repo.
---

# Ballast Feature Scaffold

## Visão geral

O Ballast é uma app .NET 10 de produto único em **Arquitetura Hexagonal / Clean**. A direção de dependência é `Api → Application → Domain`; adapters implementam portas definidas em `Application`. Uma nova feature é um **vertical slice** que toca todas as camadas. Enumere as camadas *antes* de escrever código — o erro mais frequente é esquecer uma migration, um validator ou um atributo de autorização.

Raiz do projeto: `backend/src/`. Composition root: `Ballast.Api/BallastApiModule.cs` (compõe cada `*Module.cs`).

## Checklist de camadas

Crie um item de TodoWrite por camada, nesta ordem.

### 1. Domain — `Ballast.Domain/`
- Entidade em `Entities/<Módulo>/<Entity>.cs`. Herde `BaseEntity` (dá `Id` Guid v7, `CreatedAtUtc`, `CreatedByUserId`, `UpdatedAtUtc`, `UpdatedByUserId`). Adicione soft-delete `DeletedAtUtc` se o recurso for deletável.
- Enums em `Entities/<Módulo>/` (ex.: um enum de status). Invariantes ficam aqui, não no EF nem na API.
- Zero dependências — Domain não referencia nada.

### 2. Application — `Ballast.Application/`
- **Use case:** `UserCases/<Módulo>/<Entity>s/<Verbo><Entity>UseCase.cs` + uma `I<Verbo><Entity>UseCase`. Retorna um DTO (ou `null` em falha de validação); o controller envelopa em `Result<T>`.
- **Porta:** nova preocupação de persistência → `Interfaces/<Módulo>/I<Entity>Store.cs`.
- **Request/DTO:** ao lado do use case.
- **Validação:** implemente `IValidator<TRequest>` retornando `ValidationResult` (`ValidationResult.Ok()` / `ValidationResult.Fail(errors)`). No use case, injete o validator + `IValidationErrorCollector`; em `!validation.IsValid`, empilhe os erros e retorne `null` (o pipeline mapeia para **422/400**).
- **Ids + user:** injete `IEntityIdGenerator` (`NewId()` → Guid v7) e `ICurrentUserContext` (`UserId`). Defina `Id` + `SetCreatedBy(userId)` antes de persistir.
- **DI:** registre no `Add*Application` do módulo (ex.: `AddPipelineApplication`).

### 3. Adapter (PostgreSQL) — `Ballast.Adapters.PostgresSQL/`
- **DbSet + config:** adicione `DbSet<Entity>` e um bloco `OnModelCreating` (nome de tabela, max lengths, índices, enum `HasConversion<string>()`) ao **`BallastAppDbContext`** (`App/BallastAppDbContext.cs`, schema `app`) — entidade de domínio/app vai aqui, nunca no `BallastIdentityDbContext`. **Nunca** crie FK ou navegação para `ApplicationUser`: referências a usuário são `Guid?` puros (ver a invariante no `CLAUDE.md`).
- **Store impl:** `<Módulo>/Ef<Entity>Store.cs : I<Entity>Store` — **scoped**, LINQ puro + `SaveChangesAsync` (provider-agnóstico: funciona no Npgsql e no EF InMemory dos testes E2E; use `.ToLower().Contains(...)` p/ busca case-insensitive, `RemoveRange` p/ deletes — evite `ExecuteDelete`/SQL bruto).
- **DI:** registre `services.AddScoped<I<Entity>Store, Ef<Entity>Store>()` no `BallastPersistenceModule.AddBallastPersistence`.
- **Migration:**
  ```bash
  dotnet ef migrations add <Nome> \
    --project src/Ballast.Adapters.PostgresSQL \
    --startup-project src/Ballast.Api \
    --context BallastAppDbContext \
    --output-dir App/Migrations
  ```
  Aplicada automaticamente no startup (`BallastProgramSetup.RunSeedOnStartupAsync`, só em provider relacional).

### 4. API — `Ballast.Api/Controllers/<Módulo>/`
- Controller `<Recurso>Controller.cs`, rota `/v1/ballast/<recurso>`, `[Authorize]` (toda rota exige JWT). Ações Admin-only → `[Authorize(Policy = "AdminOnly")]`.
- Retorne `Result<T>.Ok(data)` / `Result<T>.Fail(messages, 400|404|409)`. Endpoints de listagem recebem `[FromQuery] PagedRequest` e retornam `Result<CursorPage<T>>` (valide que `Cursor` é um GUID).
- Rate limiting: `[EnableRateLimiting("api")]`.

### 5. Testes
- **Unit** — `Ballast.Tests/Application/<Módulo>/<Entity>s/<UseCase>Tests.cs` (xUnit + Moq; mocke `I<Entity>Store`; asserte validação + mapeamento).
- **E2E** — `Ballast.Tests.E2E/<Módulo>/<Recurso>E2ETests.cs` (`BallastWebApplicationFactory`, EF InMemory). Cubra o caminho feliz **e pelo menos um caso de falha de auth/validação** (401 sem token, 400 cursor inválido, etc.).

### 6. Bruno
- Adicione uma request em `backend/bruno-requests/<módulo>/` com body de exemplo + header `Authorization`.

## Erros comuns (common misses)

| Camada | Esquecido | Sintoma |
|---|---|---|
| Validator | campo novo, sem regra no `IValidator` | dado inválido chega no use case, 500 em vez de 422 |
| Migration | `DbSet` adicionado, `dotnet ef migrations add` esquecido | compila, mas falha em runtime na primeira query |
| Policy de auth | endpoint só com `[Authorize]` | um Client consegue chamar ação de Admin |
| DI | store/use case não registrado no `*Module.cs` | `Unable to resolve service` em runtime |
| LINQ provider-agnóstico | `ExecuteDelete`/SQL bruto | E2E no EF InMemory quebra (não traduzível) |
| Caso de auth no E2E | só o caminho feliz testado | regressões de autorização passam batido |

## Replicar um slice existente

O slice de **projects** é a implementação de referência. Faça grep dele nas camadas primeiro, depois espelhe:

```bash
grep -rln "PipelineProject\|Projects" \
  backend/src/Ballast.Domain \
  backend/src/Ballast.Application \
  backend/src/Ballast.Adapters.PostgresSQL \
  backend/src/Ballast.Api/Controllers
```

Arquivos-chave: `Domain/Entities/Pipeline/PipelineProject.cs`, `Application/UserCases/Pipeline/Projects/CreateBallastProjectUseCase.cs`, `Adapters.PostgresSQL/Pipeline/EfPipelineProjectStore.cs`, `Api/Controllers/Pipeline/ProjectsController.cs`, `Tests/Application/Pipeline/Projects/`, `Tests.E2E/Pipeline/ProjectsE2ETests.cs`.
