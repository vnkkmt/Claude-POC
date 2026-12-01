# Backend (.NET) rules

## Architecture
- Projects: Domain ← Application ← Infrastructure ← Api. Dependencies point inward only.
- Domain has no package references. No EF attributes on entities; configure in `Infrastructure/Persistence/Configurations/`.
- Use cases live in `Application/Features/<Area>/Commands|Queries/<UseCase>/` as Command/Query + Handler + Validator.
- Api is thin: endpoints map HTTP → command/query and return the result. No business logic in `Api/`.

## Conventions
- async/await all the way; pass `CancellationToken` through every handler.
- Return `Result<T>` from handlers for expected failures; throw only for truly exceptional cases.
- Errors reach clients as RFC 7807 `ProblemDetails` (handled by middleware).
- DTOs are `record`s. Never return entities from endpoints.
- Validation with FluentValidation, run by the pipeline behavior. Don't validate in handlers.
- Read queries use `AsNoTracking()` and project to DTOs with `Select`. Avoid N+1; page with `PagedResult<T>`.
- `TaskItem` uses `RowVersion` for optimistic concurrency. Handle `DbUpdateConcurrencyException` → 409.
- Audit fields (`CreatedAt`, `UpdatedAt`) and `ActivityLog` entries are written by interceptors, not by handlers.

## Migrations
- Create: `dotnet ef migrations add <PascalCaseName> -p src/TaskFlow.Infrastructure -s src/TaskFlow.Api`
- Review the generated SQL before applying: `dotnet ef migrations script --idempotent`
- Never edit a migration that has been merged; add a new one.

## Tests
- Unit tests: `tests/TaskFlow.Application.Tests` (xUnit + FluentAssertions). One test class per handler.
- Integration tests: `tests/TaskFlow.Api.IntegrationTests` use WebApplicationFactory + Testcontainers SQL Server.
- Test names: `Method_Scenario_ExpectedResult`.
