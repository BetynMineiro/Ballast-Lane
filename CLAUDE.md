# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

**Ballast** is an academic LLM-powered document processing pipeline that transforms requirement documents into structured technical artifacts (domain models, architecture proposals, Mermaid diagrams, web/mobile PoCs, and documentation).

- **Backend**: .NET 10, ASP.NET Core — ports 5017 (HTTP) / 7017 (HTTPS). The frontend dev server points at HTTP `5017` (`NEXT_PUBLIC_BALLAST_API_URL`); `appsettings.json` `ApiBaseUrl` / `.env.example` use HTTPS `7017`.
- **Frontend**: Next.js 16, port 4000
- **State**: **All state is persisted to PostgreSQL** (Npgsql + EF Core) and survives restart, split across **two DbContexts sharing one database**: `BallastIdentityDbContext` (schema `identity` — ASP.NET Core Identity tables plus refresh tokens, password reset codes and email confirmation tokens) and `BallastAppDbContext` (schema `app` — projects, artifact versions, per-step artifacts, input documents, final artifacts, HTML PoCs, and file bytes in `StoredFiles`). Each owns its own `__EFMigrationsHistory` in its own schema and its own `Migrations/` folder. **There is no FK between the two**: audit columns (`CreatedByUserId`/`UpdatedByUserId` on `BaseEntity`) are plain `Guid?` with no navigation to `ApplicationUser` — that invariant is what keeps the contexts independent, and it is enforced by `Ballast.Tests/Adapters/PostgresSQL/DbContextSeparationTests.cs`. The pipeline runs synchronously within the request scope, so its EF stores are scoped. The EF **InMemory** provider is used only for E2E tests, with a separate in-memory database name per context.
- **Auth**: ASP.NET Core Identity persisted to **PostgreSQL** (Npgsql + EF Core migrations) as the real provider, based on the `TrueRock-Labs/genesis` auth base repo. The EF Core **InMemory** provider is used **only for E2E tests** (selected via `Testing:UseInMemoryDatabase=true`, set by `BallastWebApplicationFactory`). Provider selection lives in `Ballast.Adapters.PostgresSQL/BallastProviderSelection.cs` and is applied by both `IdentityPersistenceModule.AddBallastIdentityPersistence` and `AppPersistenceModule.AddBallastAppPersistence`, which `BallastPersistenceModule.AddBallastPersistence` composes: InMemory when the flag is set, otherwise `UseNpgsql(ConnectionStrings:Default)` with an explicit `MigrationsHistoryTable` per schema. Identity is wired via `AddBallastIdentity` (`.AddEntityFrameworkStores<BallastIdentityDbContext>()`). The stores are a single provider-agnostic set (pure LINQ + `SaveChangesAsync`, no raw SQL) shared by both providers. On startup `BallastProgramSetup.RunSeedOnStartupAsync` applies migrations for **both** contexts (`Database.MigrateAsync`, relational only — guarded by `IsRelational()`; identity first) then runs the idempotent seed. All routes require a JWT; user create/update and other admin actions are `Admin`-only. Two roles: `Admin` + `Client` (register self-assigns `Client`). Email is a **logging stub** (`Ballast.Adapters.Email.LoggingNotificationService`) that prints confirmation/reset codes to the console instead of sending. The seed ensures the two users on every boot: `admin@admin.com`/`Admin@123` (Admin) and `client@client.com`/`Client@123` (Client), both `EmailConfirmed=true`. Endpoints live under `v1/ballast/auth|users|roles/...`. Projects: `Ballast.Adapters.PostgresSQL` (`Identity/` — context + `Stores/` + `Migrations/` + seed + design-time factory; `App/` — context + `Stores/` + `Storage/` + `Migrations/` + design-time factory) and `Ballast.Adapters.Email` (stub). JWT config in `appsettings.json` (`Jwt`/`LoginNotification`).

### Auth database (PostgreSQL)

```bash
cd backend

# Start local Postgres (host port 5433 -> container 5432; db/user/pass = ballast/postgres/postgres)
docker compose up -d

# ONE-OFF, for a database created before the identity/app schema split: the migrations were reset
# into the two schemas, so a pre-split database still holding the old tables in `public` is NOT
# migrated — startup creates `identity` and `app` alongside them and silently ignores the old data.
# Wipe the volume instead:
docker compose down -v && docker compose up -d

# Point the API at it (user-secret, or use appsettings.Development.json which defaults to port 5432)
dotnet user-secrets set "ConnectionStrings:Default" "Host=localhost;Port=5433;Database=ballast;Username=postgres;Password=postgres" --project src/Ballast.Api

# Migrations auto-apply on API startup. To apply manually:
dotnet ef database update --project src/Ballast.Adapters.PostgresSQL --startup-project src/Ballast.Api --context BallastIdentityDbContext
dotnet ef database update --project src/Ballast.Adapters.PostgresSQL --startup-project src/Ballast.Api --context BallastAppDbContext

# Add a new migration (--context is mandatory — there are two design-time factories):
dotnet ef migrations add <Name> --project src/Ballast.Adapters.PostgresSQL --startup-project src/Ballast.Api --context BallastIdentityDbContext --output-dir Identity/Migrations
dotnet ef migrations add <Name> --project src/Ballast.Adapters.PostgresSQL --startup-project src/Ballast.Api --context BallastAppDbContext --output-dir App/Migrations
```

## Commands

### Backend

```bash
cd backend

# Run the API
dotnet run --project src/Ballast.Api

# Run unit tests
dotnet test src/Ballast.Tests/

# Run E2E tests
dotnet test src/Ballast.Tests.E2E/

# Run a single test
dotnet test src/Ballast.Tests/ --filter "FullyQualifiedName~TestClassName"
```

### Frontend

```bash
cd frontend
npm install

# Development server (Turbopack, port 4000)
npm run dev

# Production build
npm run build && npm start

# Run tests
npm run test:run

# Lint + typecheck + format + test
npm run check

# Run a single test file
npx vitest run path/to/test.ts
```

### LLM Configuration (User Secrets)

```bash
dotnet user-secrets set "Llm:Providers:azure:ApiKey" "..." --project backend/src/Ballast.Api
dotnet user-secrets set "Llm:Providers:openai:ApiKey" "..." --project backend/src/Ballast.Api
dotnet user-secrets set "Llm:Providers:anthropic:ApiKey" "..." --project backend/src/Ballast.Api
```

Frontend environment: copy `frontend/.env.example` to `frontend/.env.local` and set `NEXT_PUBLIC_BALLAST_API_URL`.

## Architecture

### Backend: Hexagonal (Ports & Adapters)

```
Ballast.Api              → ASP.NET Core host, 11 controllers (Auth/ ×3, Dev/ ×1, Pipeline/ ×7), middleware
Ballast.Application      → Use cases (UserCases/), agents, pipeline orchestration
Ballast.Domain           → Entities (PipelineProject, ArtifactVersion, PipelineArtifact), zero dependencies
Ballast.CrossCutting     → Result pattern, FluentValidation integration, middleware
Ballast.Adapters.LLM     → Multi-provider routing (Azure OpenAI, OpenAI, Anthropic)
Ballast.Adapters.PostgresSQL → EF Core: two DbContexts on one database — BallastIdentityDbContext (schema identity) + BallastAppDbContext (schema app), each with its own stores and migrations
Ballast.Adapters.Email   → Logging notification stub (prints codes to console)
```

Dependency direction: `Api → Application → Domain`. Adapters implement interfaces defined in `Application` (`Interfaces/{Auth,Llm,Notifications,Pipeline,Storage}`).

**DI composition via modules**: each project/adapter exposes a `*Module.cs` with an `Add*(services[, configuration])` extension method. `Ballast.Api/BallastApiModule.cs` composes them all (`AddPipelineApplication`, `AddLlmAdapter`, `AddBallastPersistence`, `AddBallastIdentity`, `AddAuthApplication`, `AddEmailAdapter`). To wire a new adapter, add its `*Module.cs` and register it there. Note: the pipeline UI polls over HTTP — there is no SignalR.

### Agent Pipeline (10 steps, resumable & retryable)

Each step writes a `BallastPipelineArtifact` with JSON/HTML content to PostgreSQL (`BallastAppDbContext`). Steps can be individually retried or rewound without re-running prior steps.

| Step | Agent | Output | LLM Category |
|------|-------|--------|--------------|
| 1 | file-agent | `chunks.json` | — |
| 2 | insight-agent | `insights.json` | `reasoning` |
| 3 | market-agent | `market-analysis.json` | `research` |
| 4 | model-agent | `domain-model.json` | `structured` |
| 5 | architecture-agent | `architecture.json` | `reasoning` |
| 6 | diagram-agent | Mermaid JSON | `structured` |
| 7 | poc-web-agent | `index.html` | `structured` |
| 8 | poc-mobile-agent | `mobile-poc.html` | `structured` |
| 9 | doc-agent | `documentation.md` | `reasoning` |
| 10 | packaging-agent | `packaging-manifest.json` | — |

### Multi-Model Routing

Three independent LLM categories configured in `appsettings.json`:
- `reasoning` → most capable model (e.g., o3)
- `research` → broad knowledge (e.g., gpt-4.1)
- `structured` → fast JSON output (e.g., gpt-4.1-mini)

Implemented in `Ballast.Adapters.LLM/CategoryRoutingLlmAdapter.cs`.

### Versioning & Branching

`refine` creates a new `BallastArtifactVersion` branching from any prior pipeline step, copying parent outputs and re-running forward. This enables non-destructive iteration.

### Frontend Structure

```
app/[locale]/(ballast)/ballast/  → Project list, create, edit/run pages
lib/api/ballast/                 → HTTP client for all API calls
lib/ballast/                     → Pipeline helpers, auto-continue logic, status mapping
components/                      → UI components (forms, tables, pipeline viewer)
messages/                        → i18n strings (pt, en, es)
```

The pipeline view auto-polls and auto-continues steps based on execution status from `lib/ballast/` helpers.

**Unsaved-changes guard**: forms render `components/shared/unsaved-changes-guard.tsx`, which (while dirty) arms a browser `beforeunload` warning, intercepts internal `<a>` clicks, and pushes a **history sentinel** to catch the browser Back button. Because that sentinel makes `router.back()` unsafe while dirty, any **intentional** app-initiated leave (after a successful save, or a confirmed cancel/discard) must pass the dirty flag to `useBackToList` (`backToList(path, isDirty())` — see `lib/navigation/use-back-to-list.ts`): armed → `router.push` (bypasses the guard), clean → `router.back()` (restores the list's filtered URL). Ballast forms that already leave via a plain `router.push` are inherently guard-safe.

### Key Files

- `backend/src/Ballast.Api/appsettings.json` — CORS, rate limit, LLM routing config
- `backend/src/Ballast.Application/AgentPipeline/` — All 10 agents + executor + context
- `backend/src/Ballast.Application/Interfaces/` — Port contracts (stores, LLM adapter, storage)
- `backend/src/Ballast.Adapters.PostgresSQL/` — EF: `Identity/` (context + `Stores/` + `Migrations/` + seed) and `App/` (context + `Stores/` + `Storage/` + `Migrations/`), with `BallastProviderSelection.cs` choosing Npgsql vs InMemory
- `frontend/lib/api/ballast/` — API client calls
- `frontend/lib/ballast/` — Pipeline UI logic

## Testing Notes

- Backend tests use xUnit + Moq; E2E tests use the full in-memory stack (no mocks for stores) via `BallastWebApplicationFactory` (sets `Testing:UseInMemoryDatabase=true` to select the EF Core InMemory provider)
- Frontend tests use Vitest + jsdom with MSW for API mocking (`vitest.config.ts`)
- Test projects: `Ballast.Tests` (unit), `Ballast.Tests.E2E` (E2E)
- `bruno-requests/` is a [Bruno](https://usebruno.com) collection for manual API exploration (env vars in `bruno-requests/environments/`)
