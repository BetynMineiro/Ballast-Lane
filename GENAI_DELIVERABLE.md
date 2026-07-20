# Generative AI Tools — Deliverable

> Exercise brief: [**Net - BLA - Technical Interview Exercise - V6.pdf**](<Net - BLA - Technical Interview Exercise - V6.pdf>) → *"Imagine you're tasked with generating a RESTful API for a simple task management system… write the prompt you would use… show the output… describe how you validated / corrected / handled edge cases, authentication, or validations."*

This document answers that item **and** shows the actual workflow used to assemble Ballast.

---

## 1. How I work with GenAI (context engineering, not one-shot prompting)

I don't paste a giant prompt and hope. I **ground generation** in three things, so the model already produces code in our architecture:

1. **Base repositories I maintain** — Ballast was assembled by combining two hexagonal base repos of mine, used as foundation and reference:
   - [`TrueRock-Labs/genesis`](https://github.com/TrueRock-Labs/genesis) → **auth / identity base** → became Ballast's auth layer (ASP.NET Identity + JWT + Admin/Client roles).
   - [`BetynMineiro/prophet-agents`](https://github.com/BetynMineiro/prophet-agents) → **LLM / agent-orchestration base** → became the multi-agent pipeline + the provider-agnostic `Ballast.Adapters.LLM`.

   Referencing real repos gives the model concrete, battle-tested patterns instead of invented ones.

2. **Always-on project rules** — [`CLAUDE.md`](CLAUDE.md) describes the architecture, ports, DI modules, and test setup. It is loaded on every request.

3. **On-demand skills** — I encode my conventions as **skills** (Claude Code `SKILL.md` format — not `.rules`), evolved from the ones I already keep in my `seven` monorepo (`seven-feature-scaffold`, `seven-quality-gates`):
   - [`.claude/skills/ballast-feature-scaffold/`](.claude/skills/ballast-feature-scaffold/SKILL.md) — the hexagonal vertical-slice checklist (Domain → Application → EF → API → tests) + a "common misses" table.
   - [`.claude/skills/ballast-quality-gates/`](.claude/skills/ballast-quality-gates/SKILL.md) — verification commands, anti-gaming restrictions, and the **definition of "done"**.

The point: `ballast-feature-scaffold` pre-encodes exactly what the exercise asks about (validators, migrations, authorization policies, edge cases), and `ballast-quality-gates` defines when the AI output can be considered done. So "critical thinking about AI-generated code" is enforced *by construction*, then verified by tests.

---

## 2. Scenario (from the brief)

A RESTful API for a simple **task management** system:

- CRUD tasks.
- Each task has `title`, `description`, `status`, `due_date`.
- Tasks are associated with a user (the user model already exists — in Ballast that's the ASP.NET Identity inherited from `genesis`).

---

## 3. The prompt

The prompt is short **because the context does the heavy lifting** — it points the model at the skill, the rules, and the reference slice:

```text
Invoke the `ballast-feature-scaffold` skill and follow it exactly.

Add a "Tasks" feature to the Ballast backend — a task-management CRUD resource,
mirroring the existing Projects vertical slice.

Requirements
- Entity `TaskItem` (Domain, inherits BaseEntity): Title (required, ≤256),
  Description (optional, ≤4096), Status (enum: Todo | InProgress | Done),
  DueDate (DateOnly?, optional), OwnerUserId (Guid — the authenticated user).
  Soft-delete via DeletedAtUtc.
- CRUD use cases (Create / List / Update / Delete) returning DTOs; List is
  cursor-paginated and scoped to the current user (OwnerUserId == ICurrentUserContext.UserId).
- Port ITaskStore; EF store EfTaskStore on BallastDbContext (scoped, pure LINQ +
  SaveChangesAsync); DbSet + config; migration AddTasks (context BallastDbContext,
  output-dir Migrations).
- TasksController at /v1/ballast/tasks, [Authorize], Result<T> envelope,
  [FromQuery] PagedRequest → Result<CursorPage<TaskDto>>.
- Validation via IValidator<CreateTaskRequest> + IValidationErrorCollector
  (invalid → 422). due_date, if provided, must not be in the past.
- Tests: xUnit unit test (mock ITaskStore) + one E2E test (happy path + a 401
  without a token). Register everything in the DI modules.

Ground the patterns:
- AUTH and Identity → as in `TrueRock-Labs/genesis` (JWT + roles); reuse what is
  already in Ballast; do NOT rewrite auth.
- architecture → the Projects slice:
  Domain/Entities/Pipeline/PipelineProject.cs,
  Application/UserCases/Pipeline/Projects/CreateBallastProjectUseCase.cs,
  Adapters.PostgresSQL/Pipeline/EfPipelineProjectStore.cs,
  Api/Controllers/Pipeline/ProjectsController.cs.

Keep LINQ provider-agnostic (no ExecuteDelete / raw SQL), or the E2E on the EF
InMemory provider breaks. Finally, respect the `ballast-quality-gates` skill.
```

Why this shape:

- **Names the skill** → the model loads the full layer checklist instead of guessing.
- **Names the reference slice and the base repos** → concrete patterns (`Result<T>`, `CursorPage<T>`, EF store, validator, auth from `genesis`), not hallucinated ones.
- **States the invariants up front** (ownership scoping, `due_date` not-in-past, soft-delete) → they become validators/tests, not afterthoughts.
- **States the constraints** (provider-agnostic LINQ, don't touch auth, respect the quality gate) → prevents the two most common regressions.

---

## 4. The output (representative sample, Ballast style)

A representative slice of what the prompt produces. It follows the repo's real conventions.

**Domain** — `Ballast.Domain/Entities/Tasks/TaskItem.cs`

```csharp
public enum TaskStatus { Todo = 0, InProgress = 1, Done = 2 }

public class TaskItem : BaseEntity          // Id (Guid v7), Created/Updated audit
{
    public Guid OwnerUserId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public TaskStatus Status { get; set; } = TaskStatus.Todo;
    public DateOnly? DueDate { get; set; }
    public DateTime? DeletedAtUtc { get; set; }   // soft delete
}
```

**Port** — `Ballast.Application/Interfaces/Tasks/ITaskStore.cs`

```csharp
public interface ITaskStore
{
    Task<CursorPage<TaskItem>> ListPageAsync(Guid ownerUserId, string? searchText,
        int pageSize, string? cursor, CancellationToken ct = default);
    Task<TaskItem?> GetByIdAsync(Guid ownerUserId, Guid id, CancellationToken ct = default);
    Task<TaskItem> CreateAsync(TaskItem entity, CancellationToken ct = default);
    Task<TaskItem?> UpdateAsync(Guid ownerUserId, Guid id, string title, string? description,
        TaskStatus status, DateOnly? dueDate, Guid updatedBy, CancellationToken ct = default);
    Task<bool> SoftDeleteAsync(Guid ownerUserId, Guid id, Guid deletedBy, CancellationToken ct = default);
}
```

**Validator** — `Ballast.Application/UserCases/Tasks/Validators/CreateTaskRequestValidator.cs`

```csharp
public class CreateTaskRequestValidator : IValidator<CreateTaskRequest>
{
    public ValidationResult Validate(CreateTaskRequest? value)
    {
        var errors = new List<string>();
        if (value is null) return ValidationResult.Fail(["Request is required."]);

        if (string.IsNullOrWhiteSpace(value.Title)) errors.Add("Title is required.");
        else if (value.Title.Trim().Length > 256) errors.Add("Title must be at most 256 characters.");

        if (!string.IsNullOrWhiteSpace(value.Description) && value.Description.Trim().Length > 4096)
            errors.Add("Description must be at most 4096 characters.");

        // Edge case: due_date must not be in the past.
        if (value.DueDate is { } due && due < DateOnly.FromDateTime(DateTime.UtcNow))
            errors.Add("Due date cannot be in the past.");

        return errors.Count == 0 ? ValidationResult.Ok() : ValidationResult.Fail(errors);
    }
}
```

**Use case** — `Ballast.Application/UserCases/Tasks/CreateTaskUseCase.cs`

```csharp
public class CreateTaskUseCase(
    ITaskStore store, IEntityIdGenerator idGenerator,
    IValidator<CreateTaskRequest> validator, IValidationErrorCollector errors,
    ICurrentUserContext currentUser) : ICreateTaskUseCase
{
    public async Task<TaskDto?> ExecuteAsync(CreateTaskRequest request, CancellationToken ct = default)
    {
        var validation = validator.Validate(request);
        if (!validation.IsValid) { foreach (var e in validation.Errors) errors.AddError(e); return null; }

        var userId = currentUser.UserId ?? Guid.Empty;
        var entity = new TaskItem
        {
            Id = idGenerator.NewId(),
            OwnerUserId = userId,
            Title = request.Title.Trim(),
            Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
            Status = request.Status ?? TaskStatus.Todo,
            DueDate = request.DueDate,
        };
        entity.SetCreatedBy(userId);

        var created = await store.CreateAsync(entity, ct);
        return TaskDto.From(created);
    }
}
```

**EF store (excerpt)** — `Ballast.Adapters.PostgresSQL/Tasks/EfTaskStore.cs`

```csharp
public sealed class EfTaskStore(BallastDbContext db) : ITaskStore
{
    public async Task<TaskItem> CreateAsync(TaskItem entity, CancellationToken ct = default)
    {
        db.Tasks.Add(entity);
        await db.SaveChangesAsync(ct);
        return entity;
    }

    public async Task<CursorPage<TaskItem>> ListPageAsync(Guid ownerUserId, string? searchText,
        int pageSize, string? cursor, CancellationToken ct = default)
    {
        var q = db.Tasks.AsNoTracking()
            .Where(t => t.OwnerUserId == ownerUserId && t.DeletedAtUtc == null);   // ownership scope
        if (!string.IsNullOrWhiteSpace(searchText))
        {
            var term = searchText.Trim().ToLower();
            q = q.Where(t => t.Title.ToLower().Contains(term));                    // provider-agnostic
        }
        var window = await q.OrderByDescending(t => t.CreatedAtUtc)
            .Take(pageSize + 1).ToListAsync(ct);
        var hasNext = window.Count > pageSize;
        var items = hasNext ? window.Take(pageSize).ToList() : window;
        return new CursorPage<TaskItem> { Items = items, HasNext = hasNext,
            NextCursor = hasNext ? items[^1].CreatedAtUtc.ToString("O") : null };
    }
    // GetById / Update / SoftDelete follow the same scoped, SaveChanges pattern.
}
```

Plus `DbSet<TaskItem> Tasks` + config (`Status.HasConversion<string>()`, `Title` max 256, index on `OwnerUserId`) in `BallastDbContext`, and:

```bash
dotnet ef migrations add AddTasks --project src/Ballast.Adapters.PostgresSQL \
  --startup-project src/Ballast.Api --context BallastDbContext --output-dir Migrations
```

**API** — `Ballast.Api/Controllers/Tasks/TasksController.cs`

```csharp
[ApiController] [Route("v1/ballast/tasks")] [EnableRateLimiting("api")] [Authorize]
public class TasksController(ICreateTaskUseCase create, IListTasksUseCase list, ...) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<Result<CursorPage<TaskDto>>>> List([FromQuery] PagedRequest request, CancellationToken ct)
    {
        if (!string.IsNullOrWhiteSpace(request.Cursor) && !Guid.TryParse(request.Cursor, out _))
            return Ok(Result<CursorPage<TaskDto>>.Fail(["Cursor must be a valid GUID."]));
        return Ok(Result<CursorPage<TaskDto>>.Ok(await list.ExecuteAsync(request, ct)));
    }

    [HttpPost]
    public async Task<ActionResult<Result<TaskDto>>> Create([FromBody] CreateTaskRequest request, CancellationToken ct)
    {
        errorCollector.Clear();
        var dto = await create.ExecuteAsync(request, ct);
        if (errorCollector.HasErrors) return BadRequest(Result<object>.Fail(errorCollector.GetErrors(), 422));
        return CreatedAtAction(nameof(Get), new { id = dto!.Id }, Result<TaskDto>.Ok(dto));
    }
}
```

**Unit test** — `Ballast.Tests/Application/Tasks/CreateTaskUseCaseTests.cs`

```csharp
[Fact]
public async Task ExecuteAsync_PastDueDate_ReturnsValidationError()
{
    var errors = new ValidationErrorCollector();
    var uc = new CreateTaskUseCase(_store.Object, _ids.Object,
        new CreateTaskRequestValidator(), errors, _currentUser.Object);

    var result = await uc.ExecuteAsync(new CreateTaskRequest {
        Title = "x", DueDate = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-1) });

    Assert.Null(result);
    Assert.Contains("Due date cannot be in the past.", errors.GetErrors());
    _store.Verify(s => s.CreateAsync(It.IsAny<TaskItem>(), It.IsAny<CancellationToken>()), Times.Never);
}
```

**E2E test** — `Ballast.Tests.E2E/Tasks/TasksE2ETests.cs`

```csharp
[Fact] public async Task Create_WithoutToken_Returns401()
{
    var resp = await _anonymousClient.PostAsJsonAsync("/v1/ballast/tasks", new { title = "t" });
    Assert.Equal(HttpStatusCode.Unauthorized, resp.StatusCode);
}

[Fact] public async Task Create_Then_List_ReturnsOnlyOwnTasks() { /* login → POST → GET → assert scoped */ }
```

---

## 5. How I validated, corrected, and handled edge cases / auth / validation

The "done" bar is itself a skill — [`.claude/skills/ballast-quality-gates/`](.claude/skills/ballast-quality-gates/SKILL.md) — with the verification commands, the anti-gaming restrictions (no silencing warnings, no committed secrets, no destructive migration without a rollback plan), and rollback discipline. AI output is held to it.

**Validation (of the AI output).** Nothing is trusted until it's green:

- `dotnet build` → `dotnet test src/Ballast.Tests/` (unit) → `dotnet test src/Ballast.Tests.E2E/` (E2E on EF InMemory).
- The skill's **"common misses" table** is the review checklist: validator present? migration generated? `[Authorize]` + correct policy? store/use case registered in the DI module? LINQ provider-agnostic?
- End-to-end smoke: run the API against Postgres, hit the endpoint, and confirm the data **survives a restart** (proves it's persisted, not in memory).

**Corrections I routinely make to AI output** (observed while building Ballast):

- *Missing validator* → invalid input reached the use case and 500'd. Added `IValidator<T>` so it returns **422**.
- *Missing migration* after adding a `DbSet` → builds, fails at first query. Always run `dotnet ef migrations add … --context BallastDbContext`.
- *`ExecuteDelete` / raw SQL* → not translatable by the **EF InMemory** provider, so E2E broke. Rewrote as `RemoveRange` + `SaveChanges`.
- *Only `[Authorize]`* on an admin action → a `Client` could call it. Tightened to `[Authorize(Policy = "AdminOnly")]`.
- *Frontend route guard only* → direct-URL access bypassed it. Enforced authorization on the **server**, not just navigation.

**Edge cases handled:**

- `status` as a constrained **enum** persisted via `HasConversion<string>()` (readable, migration-safe).
- `due_date` optional; **rejected if in the past** (validator) — timezone-safe by comparing `DateOnly` in UTC.
- **Ownership scoping**: every query filters `OwnerUserId == currentUser.UserId`, so users can't read/modify others' tasks even with a valid id (no IDOR).
- **Soft delete** (`DeletedAtUtc`) instead of hard delete — consistent with the rest of the domain.
- **Cursor pagination** with a GUID-validated cursor (bad cursor → 400, not 500).

**Auth:** reused the **JWT + ASP.NET Identity** layer inherited from [`TrueRock-Labs/genesis`](https://github.com/TrueRock-Labs/genesis) (Admin/Client roles). Every task route requires a token (`[Authorize]`); the E2E suite asserts the **401 without a token** and the ownership scoping — so the AI's output can't silently ship an unauthenticated or cross-user endpoint.

---

See [`README.md`](README.md) for architecture and setup, and [`USER_STORY.md`](USER_STORY.md) for the product framing.
