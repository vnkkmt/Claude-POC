# Backend (.NET) rules

## Architecture

- Projects: Domain ← Application ← Infrastructure ← Api. Dependencies point inward only.
- Domain has no package references. No EF attributes on entities; configure in `Infrastructure/Persistence/Configurations/`.
- Use cases live in `Application/Features/<Area>/Commands|Queries/<UseCase>/` as Command/Query + Handler + Validator.
- Api is thin: minimal-API endpoint groups in `Api/Endpoints/<Area>Endpoints.cs` map HTTP → command/query, `ISender.Send`, then `result.ToHttpResult()`. No business logic or `DbContext` in `Api/`.
- Dispatch with MediatR (`IRequest<Result<T>>` + `IRequestHandler`). Handlers depend on `IApplicationDbContext`, not `TaskFlowDbContext`.
- Adding a feature/use case: follow the `dotnet-feature-slice` skill (`.claude/skills/dotnet-feature-slice/`), which has step order and code templates.

## Conventions

- async/await all the way; pass `CancellationToken` through every handler.
- Return `Result<T>` from handlers for expected failures; throw only for truly exceptional cases.
- Errors reach clients as RFC 7807 `ProblemDetails` (handled by middleware).
- DTOs are `record`s. Never return entities from endpoints.
- Validation with FluentValidation, run by a MediatR `IPipelineBehavior<,>` before the handler. Validation failures return a 400 `ValidationProblem`. Don't validate in handlers.
- Read queries use `AsNoTracking()` and project to DTOs with `Select`. Avoid N+1; page with `PagedResult<T>`.
- `TaskItem` uses `RowVersion` for optimistic concurrency. Handle `DbUpdateConcurrencyException` → 409.
- Audit fields (`CreatedAt`, `UpdatedAt`) and `ActivityLog` entries are written by interceptors, not by handlers.

## Database

- Local dev DB is SQL Server in Docker: `docker compose up -d sqlserver` from the repo root. The SA password lives in the git-ignored `.env`.
- The connection string comes from `dotnet user-secrets` or the `ConnectionStrings__Default` environment variable. Never put it in `appsettings.json` or any committed file.
- Never run `docker compose down -v` or any destructive SQL command without asking.

## Build

- Run `dotnet` commands from `src/api/`. `Directory.Build.props` sets `TreatWarningsAsErrors`: fix warnings (including obsolete APIs), don't suppress them.
- Endpoint metadata (`.WithName`, `.Produces*`) feeds the generated Angular client. After an endpoint change, run `cd src/web && npm run gen:api`.

## Migrations

- Create: `dotnet ef migrations add <PascalCaseName> -p src/TaskFlow.Infrastructure -s src/TaskFlow.Api`
- Review the generated SQL before applying: `dotnet ef migrations script --idempotent -p src/TaskFlow.Infrastructure -s src/TaskFlow.Api`
- Never hand-edit files in `Migrations/` (a hook blocks it). If a migration is wrong, fix the model and run `dotnet ef migrations remove`, then regenerate.
- Never edit a migration that has been merged; add a new one.

## Tests

- Write tests first and see them fail before implementing.
- Unit tests: `tests/TaskFlow.Application.Tests` (xUnit + FluentAssertions, SQLite in-memory `TaskFlowDbContext`). One test class per handler, plus validator tests.
- Integration tests: `tests/TaskFlow.Api.IntegrationTests` use WebApplicationFactory + Testcontainers SQL Server via a shared collection fixture (needs Docker Desktop running). Use unique data per test.
- Concurrency (RowVersion → 409) tests are integration-only: SQLite doesn't generate `rowversion`.
- Test names: `Method_Scenario_ExpectedResult`.

First-time setup: `dotnet user-secrets set "ConnectionStrings:Default" "Server=localhost,1433;Database=TaskFlow;User Id=sa;Password=<.env password>;TrustServerCertificate=True"` (run in src/api/src/TaskFlow.Api), then `dotnet ef database update -p src/TaskFlow.Infrastructure -s src/TaskFlow.Api` (from src/api).
