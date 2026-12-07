---
name: dotnet-feature-slice
description: Add or extend a backend feature slice in src/api (TaskFlow .NET API) following Clean Architecture - entity, EF configuration, migration, failing tests, MediatR command/query handler, FluentValidation validator, minimal-API endpoint. Use when asked to "add an endpoint", "add a command/query/use case", "build the backend for <feature>", "backend slice", or when implementing the API part of a spec for Projects, Tasks, Comments or Dashboard.
---

# .NET feature slice

Adds one use case (or a small set of them for one feature) to the TaskFlow API, following the steps in order. Code for every step is in [templates.md](templates.md). Copy it and rename the `Project` / `CreateProject` / `GetProjects` example names.

All paths below are relative to `src/api/`, and all `dotnet` commands run from `src/api/`.

## 0. Preconditions

1. Read `src/api/CLAUDE.md`. Its rules win over anything here.
2. Read the feature spec `docs/specs/<feature>.md`, especially §3 Acceptance criteria, §5 Data changes and §6 API contract. **If there is no spec, stop.** Tell the user that new features start in plan mode with a spec (from `docs/specs/_template.md`).
3. List the slice you will build: the entities touched, migration name, commands/queries, routes, and error cases (400/404/409).

## 0b. Bootstrap (first slice only)

Check whether the shared plumbing exists. Create only what is missing, from templates.md → **Bootstrap**:

| Piece | Location |
|---|---|
| `Result`, `Result<T>`, `Error`, `ErrorType` | `src/TaskFlow.Application/Common/Results/` |
| `PagedResult<T>` | `src/TaskFlow.Application/Common/Paging/` |
| `ValidationBehavior<,>` | `src/TaskFlow.Application/Common/Behaviors/` |
| `IApplicationDbContext` | `src/TaskFlow.Application/Common/Abstractions/` |
| `AddApplication()` | `src/TaskFlow.Application/DependencyInjection.cs` |
| `AuditableEntity` base | `src/TaskFlow.Domain/Common/` |
| `TaskFlowDbContext`, `AddInfrastructure()` | `src/TaskFlow.Infrastructure/Persistence/`, `src/TaskFlow.Infrastructure/DependencyInjection.cs` |
| `ToHttpResult()`, ProblemDetails wiring | `src/TaskFlow.Api/Common/ResultExtensions.cs`, `Program.cs` |
| Test fixtures | `tests/TaskFlow.Api.IntegrationTests/Infrastructure/` |

Packages: per the root CLAUDE.md, **state why** for each one you add. Don't add any that's already referenced.

| Project | Package | Why |
|---|---|---|
| Application | `MediatR` | Command/query dispatch + pipeline behaviors |
| Application | `FluentValidation.DependencyInjectionExtensions` | Validators, auto-registered, run by `ValidationBehavior` |
| Application | `Microsoft.EntityFrameworkCore` | `DbSet<T>`/`IQueryable` async ops behind `IApplicationDbContext` |
| Infrastructure | `Microsoft.EntityFrameworkCore.SqlServer` | SQL Server provider |
| Api | `Microsoft.EntityFrameworkCore.Design` | `dotnet ef` tooling for migrations |
| Application.Tests | `FluentAssertions`, `Microsoft.EntityFrameworkCore.Sqlite` | Assertions; real relational in-memory DB for handler tests |
| Api.IntegrationTests | `Microsoft.AspNetCore.Mvc.Testing`, `Testcontainers.MsSql`, `FluentAssertions` | `WebApplicationFactory` + real SQL Server |

Connection string: `ConnectionStrings:Default` from user-secrets or the `ConnectionStrings__Default`
env var, never in a committed file (see `src/api/CLAUDE.md` → Database).

Infrastructure also needs a `<ProjectReference>` to Domain only through Application (already the case). Don't add Infrastructure → Api references.

## 1. Entity: `src/TaskFlow.Domain/Entities/<Entity>.cs`

- Plain C#: **no EF attributes, no package references** in Domain.
- Use private setters and a static `Create(...)` factory. Behavior methods (`Rename`, `Archive`) enforce invariants.
- Inherit `AuditableEntity`. **Never set `CreatedAt`/`UpdatedAt` yourself**: interceptors do.
- `TaskItem` carries `byte[] RowVersion`.

## 2. EF configuration: `src/TaskFlow.Infrastructure/Persistence/Configurations/<Entity>Configuration.cs`

- `IEntityTypeConfiguration<TEntity>` holds the table name, key, required/max lengths, indexes, relationships and delete behavior.
- `TaskItem`: `builder.Property(t => t.RowVersion).IsRowVersion();`
- Add a `DbSet<TEntity>` to **both** `TaskFlowDbContext` and `IApplicationDbContext`. Configurations are picked up through `ApplyConfigurationsFromAssembly`.

## 3. Migration

```bash
dotnet ef migrations add <PascalCaseName> -p src/TaskFlow.Infrastructure -s src/TaskFlow.Api
dotnet ef migrations script --idempotent -p src/TaskFlow.Infrastructure -s src/TaskFlow.Api
```

- Use the migration name from spec §5.
- **Read the generated SQL** and check it against the spec before going on. Report anything surprising (drops, renames done as drop+add).
- **Never hand-edit anything under `Migrations/`.** The `protect-generated` hook blocks it. If the migration is wrong, fix the entity/configuration, run `dotnet ef migrations remove`, and regenerate. Never touch a migration that's already merged: add a new one.

## 4. Tests first (red)

Write the tests before the handler. They must compile against the request/DTO types, so create empty `record` shells for the command/query/DTO first if needed.

- **Unit**: `tests/TaskFlow.Application.Tests/Features/<Area>/<UseCase>HandlerTests.cs`. One test class per handler. xUnit + FluentAssertions, SQLite in-memory context.
- **Validator**: `tests/TaskFlow.Application.Tests/Features/<Area>/<UseCase>ValidatorTests.cs`.
- **Integration**: `tests/TaskFlow.Api.IntegrationTests/<Area>/<Area>EndpointsTests.cs`, using the shared `TaskFlowApiFactory` (WebApplicationFactory + Testcontainers SQL Server; needs Docker Desktop running). Cover:
  - the happy path (status + body shape)
  - 400 with `ProblemDetails` validation errors
  - 404 for a missing resource
  - 409 on a concurrency conflict (for `TaskItem` updates)
- Name tests `Method_Scenario_ExpectedResult`, e.g. `Handle_DuplicateName_ReturnsConflict`.
- Map each spec §3 acceptance criterion to at least one test.
- Run `dotnet test` and **confirm the new tests fail for the expected reason** (not compile errors in unrelated code).

## 5. Command/Query + Handler: `src/TaskFlow.Application/Features/<Area>/Commands|Queries/<UseCase>/`

One folder per use case: `<UseCase>Command.cs` (or `Query`), `<UseCase>Handler.cs`, `<UseCase>Validator.cs`, plus a DTO if one isn't shared.

- Requests and DTOs are `record`s. Requests implement `IRequest<Result<T>>`.
- `async` all the way. Pass the `CancellationToken` to **every** EF call.
- Return `Result<T>` for expected failures (`Error.NotFound`, `Error.Conflict`). Throw only for truly exceptional states.
- **No validation in handlers**: that's the validator's job. Business-rule checks that need the DB (uniqueness, existence) belong in the handler and return `Result` errors.
- Queries: `AsNoTracking()`, `Select` straight into the DTO (no entity materialization, no N+1). Lists return `PagedResult<T>`.
- Updates of `TaskItem`: set the original `RowVersion` from the request, then catch `DbUpdateConcurrencyException` → `Error.Conflict`.
- Don't write `ActivityLog` entries or audit fields: interceptors own them.

## 6. Validator

- `public sealed class <UseCase>Validator : AbstractValidator<<UseCase>Command>`, in the same folder.
- Shape rules only (required, lengths, ranges, formats). It's auto-registered and run by `ValidationBehavior`, which returns a `Validation` error → 400 ProblemDetails.

## 7. Endpoint: `src/TaskFlow.Api/Endpoints/<Area>Endpoints.cs`

- A minimal-API `MapGroup("/api/<area>")` extension method, registered in `Program.cs` (matches the existing minimal-API style).
- **Thin**: bind route/body → build the command/query → `await sender.Send(...)` → `result.ToHttpResult()`. No business logic, no `DbContext`, never return entities.
- Add `.WithName("<UseCase>")`, `.Produces<TDto>(...)`, `.ProducesValidationProblem()` and `.ProducesProblem(404/409)`. The Angular client is generated from OpenAPI, so names and response types matter.
- Routes and status codes must match spec §6 exactly.

## 8. Green + done

1. `dotnet build`: zero errors, **no new warnings**.
2. `dotnet test`: everything green, including the new tests.
3. Tick the backend acceptance criteria in `docs/specs/<feature>.md`.
4. Tell the user to regenerate the client: `cd src/web && npm run gen:api`. Never hand-edit `src/web/src/app/core/api/`.
5. Suggest small Conventional Commits, e.g. `feat(projects): add Project entity and migration`, `test(projects): ...`, `feat(projects): add CreateProject endpoint`.

## Checklist

- [ ] Dependencies point inward: Domain ← Application ← Infrastructure ← Api
- [ ] Domain has no EF attributes or packages
- [ ] Migration generated, SQL reviewed, nothing in `Migrations/` hand-edited
- [ ] Tests written first and seen failing; names follow `Method_Scenario_ExpectedResult`
- [ ] Handler: `Result<T>`, CancellationToken everywhere, no validation, no audit/ActivityLog writes
- [ ] Queries: `AsNoTracking` + `Select` to record DTOs, `PagedResult<T>` for lists
- [ ] `TaskItem` concurrency → 409
- [ ] Endpoint thin, returns DTOs/ProblemDetails only, OpenAPI metadata set
- [ ] Build clean, tests green, spec ticked, `gen:api` reminder given
- [ ] Any new package justified in one line
- [ ] No connection strings or secrets in committed files
