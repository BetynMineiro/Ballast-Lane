# Ballast

**Ballast** is a full-stack .NET application that turns requirement documents, ideas, or feature descriptions into a structured set of technical artifacts — domain models, architecture proposals, Mermaid diagrams, interactive HTML PoCs, mobile wireframes, and technical documentation — using a multi-agent LLM pipeline.

It is built with **Clean / Hexagonal Architecture**, JWT authentication over **ASP.NET Core Identity + PostgreSQL**, a **Next.js** frontend, and a provider-agnostic LLM adapter (Azure OpenAI, OpenAI, Anthropic).

Assembled from two hexagonal base repositories I maintain, used as foundation and reference: [`TrueRock-Labs/genesis`](https://github.com/TrueRock-Labs/genesis) (auth / identity → the ASP.NET Identity + JWT + roles layer) and [`BetynMineiro/prophet-agents`](https://github.com/BetynMineiro/prophet-agents) (LLM / agent orchestration → the multi-agent pipeline + provider-agnostic LLM adapter). See [`GENAI_DELIVERABLE.md`](GENAI_DELIVERABLE.md) for how they grounded the generation.

- **Backend**: .NET 10, ASP.NET Core Web API (default `https://localhost:7017`)
- **Frontend**: Next.js 16 / React 19 (`http://localhost:4000`)
- **Persistence**: everything — auth, projects, and the full pipeline domain (versions, artifacts, files) — is persisted to **PostgreSQL** (Npgsql + EF Core migrations)

> 📖 **User story & design rationale**: [`USER_STORY.md`](USER_STORY.md) — the informal user story, the roles/access-control model, and the multi-model GenAI orchestration proposition (with a link to the original exercise brief).
>
> 🤖 **GenAI deliverable**: [`GENAI_DELIVERABLE.md`](GENAI_DELIVERABLE.md) — the prompt-engineering workflow (skill + rules + base-repo grounding), a worked task-management API sample, and how AI output is validated/corrected. The reusable conventions are encoded as skills: [`ballast-feature-scaffold`](.claude/skills/ballast-feature-scaffold/SKILL.md) (hexagonal vertical-slice checklist) and [`ballast-quality-gates`](.claude/skills/ballast-quality-gates/SKILL.md) (verification commands + anti-gaming rules + definition of "done").

---

## What is stored where

All state is persisted to PostgreSQL — nothing is lost on restart.

| Data | Storage | DbContext / table |
|---|---|---|
| Users, roles, tokens (Identity) | PostgreSQL | `BallastIdentityDbContext` → schema `identity`: AspNet* / RefreshTokens / … |
| Projects (the CRUD entity) | PostgreSQL | `BallastAppDbContext` → schema `app`: `PipelineProjects` |
| Artifact versions + pipeline run status | PostgreSQL | `ArtifactVersions` |
| Per-step JSON artifacts | PostgreSQL | `PipelineArtifacts` |
| Uploaded input documents, final artifacts, HTML PoCs (metadata) | PostgreSQL | `PipelineInputDocuments`, `PipelineFinalArtifacts`, `PipelineHtmlPocs`, `PipelineVersionFiles` |
| File bytes (uploads + generated files) | PostgreSQL (`bytea`) | `StoredFiles` |

The pipeline is fully resumable across restarts: each step's output is a persisted artifact, so retry / rewind / continue / refine all work against durable state.

---

## What it does

You create a **project**, upload one or more **input documents** (requirement specs, product briefs, ideas in plain text, PDFs, etc.), and trigger the pipeline. The pipeline runs a sequence of specialized agents, each producing a structured artifact that feeds the next agent:

```
Input documents
       │
       ▼
 [1] file-agent          → chunks.json          (splits and normalises source text)
 [2] insight-agent       → insights.json        (entities, use cases, business rules)
 [3] market-agent        → market-analysis.json (competitors, patterns, risks)
 [4] model-agent         → domain-model.json    (aggregates, value objects, relationships)
 [5] architecture-agent  → architecture.json    (style, layers, components)
 [6] diagram-agent       → class/flow diagrams  (Mermaid)
 [7] poc-web-agent       → index.html           (navigable single-file web PoC)
 [8] poc-mobile-agent    → mobile-poc.html      (mobile wireframe / PoC)
 [9] doc-agent           → documentation.md     (full technical documentation)
[10] packaging-agent     → packaging-manifest.json (index of generated artifacts)
```

Each step is independently retryable, rewindable, and pausable. You can refine a project (change request → new version branching from any prior step) and compare versions side by side.

---

## Authentication

Authentication is **ASP.NET Core Identity** persisted to PostgreSQL, issuing **JWT** access tokens (with refresh tokens). All application routes require a valid JWT; the auth endpoints (login, register, password reset, email confirmation) are anonymous.

- **Roles**: `Admin` and `Client`. Self-registration assigns `Client`. User management and other admin actions are `Admin`-only.
- **Email** is a logging stub (`Ballast.Adapters.Email`) that prints confirmation/reset codes to the console instead of sending.
- **Seeded users** (created on every boot, `EmailConfirmed=true`):

| Email | Password | Role |
|---|---|---|
| `admin@admin.com` | `Admin@123` | Admin |
| `client@client.com` | `Client@123` | Client |

---

## Running locally

### 1. Start PostgreSQL

```bash
cd backend
docker compose up -d
# → Postgres on host port 5433 (container 5432); db/user/pass = ballast/postgres/postgres
```

### 2. Point the API at the database

The API reads `ConnectionStrings:Default`. `appsettings.Development.json` ships a sensible default; override via User Secrets if your Postgres is on a different host/port:

```bash
cd backend
dotnet user-secrets set "ConnectionStrings:Default" \
  "Host=localhost;Port=5433;Database=ballast;Username=postgres;Password=postgres" \
  --project src/Ballast.Api
```

EF Core migrations are **applied automatically on startup**.

### 3. Set the JWT signing key (User Secrets)

The JWT secret is **not** committed — set it locally (any string ≥ 32 chars; use env in production):

```bash
dotnet user-secrets set "Jwt:SecretKey" "<a-random-string-at-least-32-characters-long>" --project src/Ballast.Api
```

> The API throws a clear startup error if `Jwt:SecretKey` is missing.

### 4. Configure the LLM (User Secrets)

```bash
# Minimum: one provider key + a model. See "Configuring models" below for all options.
dotnet user-secrets set "Llm:Providers:azure:ApiKey" "<your-key>" --project src/Ballast.Api
```

> Without a key the API still starts and all CRUD/auth endpoints work; only running the pipeline returns an error.

### 5. Run the backend

```bash
cd backend
dotnet run --project src/Ballast.Api
# → https://localhost:7017  (migrations auto-apply, users are seeded)
```

### 6. Run the frontend

```bash
cd frontend
cp .env.example .env.local     # set NEXT_PUBLIC_BALLAST_API_URL if the backend is not on 7017
npm install
npm run dev
# → http://localhost:4000  (log in with a seeded user above)
```

---

## Architecture

Hexagonal (Ports & Adapters). Dependency direction: `Api → Application → Domain`. Adapters implement interfaces defined in `Application`.

```
backend/src/
├── Ballast.Api/                 ASP.NET Core host, controllers, middleware, DI composition
├── Ballast.Application/         Use cases, agents, pipeline orchestration, port interfaces
├── Ballast.Domain/              Entities (PipelineProject, ArtifactVersion, PipelineArtifact) — zero deps
├── Ballast.CrossCutting/        Result pattern, FluentValidation, pagination, middleware
├── Ballast.Adapters.LLM/        Multi-provider routing (Azure OpenAI, OpenAI, Anthropic)
├── Ballast.Adapters.PostgresSQL/ EF Core: BallastIdentityDbContext (schema identity) + BallastAppDbContext (schema app)
├── Ballast.Adapters.Email/      Logging notification stub (prints codes to console)
├── Ballast.Tests/               Unit tests (xUnit + Moq)
└── Ballast.Tests.E2E/           E2E tests (WebApplicationFactory, EF InMemory provider)

frontend/
├── app/          Next.js App Router (auth pages + ballast/users/roles)
├── components/   UI components (shadcn/ui)
├── lib/          API client, hooks, pipeline helpers
└── messages/     i18n (pt, en, es)
```

- **Business logic** (use cases + FluentValidation) is independent of both the data layer and the API.
- **Data access** is behind ports (`IPipelineProjectStore`, Identity stores) — EF Core implementations on PostgreSQL, EF InMemory provider for E2E tests.
- **Provider selection** (Npgsql vs EF InMemory) is driven by `Testing:UseInMemoryDatabase`, set only by the E2E test factory.

---

## Multi-model routing

Each agent uses one of three **LLM categories**, each routable to a different model/provider:

| Category | Used by | Recommended model type |
|---|---|---|
| `reasoning` | insight-agent, architecture-agent, doc-agent | Most capable reasoning model |
| `structured` | model-agent, diagram-agent, poc-web/mobile-agent | Fast structured-output model |
| `research` | market-agent | Model with broad knowledge |

Routing is configured entirely in `appsettings.json` / User Secrets — no code changes. Supported drivers: `AzureOpenAI`, `OpenAiV1` (OpenAI), `AnthropicMessages` (Anthropic).

### Configuring models

```bash
# Azure OpenAI (deployment name is the "Model")
dotnet user-secrets set "Llm:Providers:azure:Driver" "AzureOpenAI" --project src/Ballast.Api
dotnet user-secrets set "Llm:Providers:azure:BaseUrl" "https://YOUR-RESOURCE.openai.azure.com" --project src/Ballast.Api
dotnet user-secrets set "Llm:Providers:azure:ApiKey" "<key>" --project src/Ballast.Api
dotnet user-secrets set "Llm:Routing:reasoning:Provider" "azure" --project src/Ballast.Api
dotnet user-secrets set "Llm:Routing:reasoning:Model" "my-reasoning-deployment" --project src/Ballast.Api
# ...repeat for structured / research
```

> **`AzureOmitTemperature`**: set to `true` for deployments that reject a non-default `temperature` (e.g. `o3`, `gpt-5-nano`).

**Development pin** (single model for all categories — handy with one deployment):

```bash
dotnet user-secrets set "Llm:Development:PinAllToProvider" "azure" --project src/Ballast.Api
dotnet user-secrets set "Llm:Development:Model" "my-deployment" --project src/Ballast.Api
```

**Test the LLM route** without running the full pipeline (Development only, requires JWT):

```bash
curl -X POST https://localhost:7017/v1/ballast/dev/llm/complete \
  -H "Authorization: Bearer <token>" -H "Content-Type: application/json" \
  -d '{"message": "Say hello", "category": "reasoning"}'
```

---

## Testing

The project ships **303 automated tests** across three suites — unit and end-to-end on the backend, and unit/component on the frontend.

| Suite | Type | Count | What it covers |
|---|---|---|---|
| `Ballast.Tests` | Backend **unit** (xUnit + Moq) | 161 | Business logic in isolation — use cases, validators, and domain rules, with ports/stores mocked (data-access, business-logic, and per-endpoint handler logic) |
| `Ballast.Tests.E2E` | Backend **E2E** (WebApplicationFactory) | 27 | The full API in-process over the real stack — auth flow, projects CRUD, artifact versions, and file uploads (inputs, final artifacts, HTML PoCs) — using the EF InMemory provider (no external services) |
| `frontend` | Frontend **unit/component** (Vitest + jsdom + MSW) | 115 | React components, hooks, and API clients, with the network mocked via MSW |

```bash
# Backend — unit tests
cd backend && dotnet test src/Ballast.Tests/

# Backend — E2E tests (EF InMemory provider, no Postgres/LLM needed)
dotnet test src/Ballast.Tests.E2E/

# Frontend — unit/component tests
cd ../frontend && npm run test:run

# Frontend — lint + typecheck + format + tests in one shot
npm run check
```

---

## API overview

All routes require an `Authorization: Bearer <jwt>` header **except** the anonymous auth endpoints below.

### Auth (anonymous unless noted)

| Method | Path | Notes |
|---|---|---|
| `POST` | `/v1/ballast/auth/login` | Returns access + refresh tokens |
| `POST` | `/v1/ballast/auth/register` | Self-registration (assigns `Client`) |
| `POST` | `/v1/ballast/auth/refresh` | Rotate tokens |
| `POST` | `/v1/ballast/auth/logout` | Authorized |
| `POST` | `/v1/ballast/auth/forgot-password` · `reset-password` · `confirm-email` · `resend-confirmation` | Anonymous |
| `GET/PUT` | `/v1/ballast/users/me` | Current user (authorized) |
| `GET/POST/PUT/DELETE` | `/v1/ballast/users…` | User management (**Admin only**) |
| `GET` | `/v1/ballast/roles` | List roles (authorized) |

### Projects & pipeline (JWT required)

| Method | Path | Description |
|---|---|---|
| `GET/POST` | `/v1/ballast/projects` | List (cursor-paginated) / create projects |
| `GET/PUT/DELETE` | `/v1/ballast/projects/{id}` | Get / update / soft-delete a project |
| `PATCH` | `/v1/ballast/projects/{id}/restore` | Restore a soft-deleted project |
| `POST` | `/v1/ballast/projects/{id}/refine` | Change request → new version |
| `GET/POST/DELETE` | `/v1/ballast/projects/{id}/inputs…` | Manage input documents |
| `GET` | `/v1/ballast/projects/{id}/versions…` | List / get artifact versions + status |
| `POST` | `…/pipeline/run` · `continue/{step}` · `retry/{step}` · `rewind/{step}` | Drive the pipeline |
| `GET` | `…/pipeline/artifacts[/{type}]` | Read pipeline artifacts |
| `POST` | `/v1/ballast/dev/llm/complete` | Test LLM call (Development only) |

A [Bruno](https://www.usebruno.com/) collection is available at `backend/bruno-requests/` (`local` environment).

---

## Configuration reference

| Key | Default | Description |
|---|---|---|
| `ConnectionStrings:Default` | — | PostgreSQL connection string (User Secrets / appsettings.Development.json) |
| `Storage:Root` | `ballast` | Root prefix for stored file paths |
| `Cors:LocalhostPortFrom` / `…To` | `3000` / `5000` | Allowed localhost port range for CORS |
| `RateLimit:Api:PermitLimit` / `WindowSeconds` | `100` / `60` | API rate limit |
| `Jwt:*` | see `appsettings.json` | JWT issuer/audience/lifetime |
| `Llm:Providers:{name}:{Driver,BaseUrl,ApiKey}` | — | Provider connection (key via User Secrets) |
| `Llm:Providers:azure:AzureApiVersion` | `2024-10-21` | Azure OpenAI API version |
| `Llm:Providers:azure:AzureOmitTemperature` | `false` | `true` for deployments that reject `temperature` |
| `Llm:Routing:{category}:{Provider,Model}` | — | Per-category provider + model/deployment |
| `Llm:Development:{PinAllToProvider,Model}` | — | Dev-only: pin all categories to one model |
