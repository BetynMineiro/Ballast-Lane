# User Story

> Informal user story for the technical exercise. See the original brief:
> [**Net - BLA - Technical Interview Exercise - V6.pdf**](<Net - BLA - Technical Interview Exercise - V6.pdf>).

## Context

The exercise asks for a full-stack .NET application with a data layer, CRUD API, a second API for user creation / login / authorized endpoints, a business logic layer, tests, and a frontend — plus a demonstration of fluency with **Generative AI tools**.

**Ballast** answers this with a real product idea rather than a throwaway CRUD: a tool that turns a **prompt + input files** into a chain of technical artifacts (domain model, architecture, diagrams, PoCs, documentation) using a **multi-model LLM orchestration** — while the surrounding app provides the CRUD, authentication, access control, and tests the exercise requires.

It was assembled from two hexagonal base repos of mine: [`TrueRock-Labs/genesis`](https://github.com/TrueRock-Labs/genesis) (auth) and [`BetynMineiro/prophet-agents`](https://github.com/BetynMineiro/prophet-agents) (LLM orchestration) — see [`GENAI_DELIVERABLE.md`](GENAI_DELIVERABLE.md).

## Personas & access control

Access control is intentionally simple — two roles — so the panel can evaluate authorization end to end against the requirements:

- **Admin** — the platform operator (and, for this exercise, the evaluator). Manages users and roles, and has access to every endpoint. Represents the "basic access control" needed to demonstrate authorized vs. non-authorized endpoints.
- **Client** — the product/engineering user who actually uses the GenAI value: creates projects, uploads input documents, runs the pipeline, and reviews the generated artifacts. Self-registration assigns this role.

Seeded for the demo: `admin@admin.com` / `Admin@123` (Admin), `client@client.com` / `Client@123` (Client).

## The story

> **As a Client**, I want to turn a rough idea or a requirement document into concrete technical artifacts — a domain model, an architecture proposal, diagrams, and runnable PoCs — by uploading my files and triggering a pipeline, **so that** I can evaluate and iterate on a solution design in minutes instead of hand-wiring it.

> **As a Client**, I want each pipeline step to produce an inspectable artifact that I can review, retry, rewind, or refine, **so that** I stay in control of the output and can branch a new version from any step with a change request.

> **As an Admin**, I want to create users and assign roles, and to keep admin-only actions behind authorization, **so that** access to the system is controlled and auditable.

## The GenAI proposition

The core idea: **generate PoCs from a prompt + input files, one orchestrated step at a time.**

1. **Input** — a project (the CRUD entity) plus one or more uploaded documents / a prompt.
2. **Orchestration** — a chain of specialized agents. Each step **produces an artifact** (`chunks → insights → market → domain model → architecture → diagrams → web PoC → mobile PoC → documentation → packaging manifest`). The artifact of one step is the analyzed input of the next — the pipeline *reasons in stages* rather than in a single prompt.
3. **Inspectable & resumable** — every artifact is persisted for review; any step can be retried, rewound, or refined into a new branching version.

### Why provider-agnostic multi-model orchestration

Different steps have different needs, so the implementation focuses on being able to **route each step to the best-fit model, agnostically across providers**:

| Category | Fits steps that need… | Example |
|---|---|---|
| `reasoning` | deep analysis / synthesis | insight, architecture, documentation |
| `structured` | fast, precise JSON output | domain model, diagrams, PoCs |
| `research` | broad world knowledge | market analysis |

Each category maps to an independent **provider + model** combination — **Azure OpenAI, OpenAI, or Anthropic** — chosen entirely through configuration (no code changes). This lets you pick the strongest model where it matters, a cheaper/faster one where it doesn't, and swap providers freely without touching the pipeline. A **Development pin** collapses all categories onto a single deployment when you only have one available.

This is the "critical thinking when evaluating AI-generated code" the exercise asks for, applied at the architecture level: the value is not one prompt, but an **orchestration** that decomposes the problem, produces reviewable artifacts, and stays model-agnostic.

## How it maps to the requirements

| Requirement | In Ballast |
|---|---|
| CRUD data + API + data layer | `PipelineProject` (PostgreSQL) with cursor-paginated CRUD endpoints behind `IPipelineProjectStore` |
| Second API: user creation / login / authorized endpoints | ASP.NET Identity + JWT, roles Admin/Client, anonymous auth endpoints + authorized/Admin-only routes |
| Business logic layer independent of data & API | `Ballast.Application` use cases + FluentValidation (hexagonal) |
| Unit tests (data, business, API) | `Ballast.Tests` (161) + `Ballast.Tests.E2E` (27) |
| Frontend (CRUD, responsive, structured) | Next.js 16 / React 19, projects/users/roles, i18n |
| GenAI tools fluency + prompt engineering | The multi-agent, multi-model pipeline (this document) + the [`GENAI_DELIVERABLE.md`](GENAI_DELIVERABLE.md) (prompt + worked sample + validation) |

See [`README.md`](README.md) for setup, architecture, and the full endpoint list.
