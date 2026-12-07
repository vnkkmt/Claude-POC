# TaskFlow — Folder Structure

Companion to `taskflow-poc-plan.md` (section 4). Angular is organized **by feature**; .NET uses **Clean Architecture with vertical slices**. Feature names match on both sides.

## Top level (monorepo)

```
taskflow/
├── CLAUDE.md
├── .claude/                 # skills, agents, commands, hooks, settings.json
├── .mcp.json
├── docker-compose.yml       # SQL Server (+ api/web later)
├── docs/
│   ├── adr/                 # architecture decision records
│   └── specs/               # one intent/spec per feature (from _template.md)
├── db/seed/
├── src/
│   ├── api/                 # .NET solution
│   └── web/                 # Angular app
└── .github/workflows/
```

## .NET backend (`src/api`)

```
src/api/
├── CLAUDE.md
├── TaskFlow.sln
├── Directory.Build.props            # nullable, warnings-as-errors, LangVersion
├── src/
│   ├── TaskFlow.Domain/             # pure C#, no dependencies
│   │   ├── Entities/
│   │   ├── Enums/
│   │   ├── Common/                  # BaseEntity, IAuditable, Result<T>
│   │   └── Exceptions/
│   ├── TaskFlow.Application/        # depends only on Domain
│   │   ├── Common/
│   │   │   ├── Interfaces/          # IAppDbContext, ICurrentUser, IDateTime
│   │   │   ├── Behaviors/           # validation / logging pipeline
│   │   │   └── Models/              # PagedResult<T>
│   │   └── Features/
│   │       ├── Auth/
│   │       ├── Projects/
│   │       │   ├── Commands/CreateProject/
│   │       │   │   ├── CreateProjectCommand.cs
│   │       │   │   ├── CreateProjectHandler.cs
│   │       │   │   └── CreateProjectValidator.cs
│   │       │   ├── Queries/GetProjects/
│   │       │   └── Dtos/
│   │       ├── Tasks/
│   │       ├── Comments/
│   │       └── Dashboard/
│   ├── TaskFlow.Infrastructure/
│   │   ├── Persistence/
│   │   │   ├── AppDbContext.cs
│   │   │   ├── Configurations/      # one IEntityTypeConfiguration per entity
│   │   │   ├── Migrations/          # generated — protected by hook
│   │   │   └── Interceptors/        # audit fields, activity log
│   │   ├── Identity/                # JwtTokenService, PasswordHasher
│   │   └── DependencyInjection.cs
│   ├── TaskFlow.Api/
│   │   ├── Endpoints/               # one file per feature
│   │   ├── Middleware/              # exception → ProblemDetails
│   │   ├── Hubs/                    # SignalR (later)
│   │   ├── Program.cs
│   │   └── appsettings*.json
│   └── TaskFlow.Mcp/                # custom MCP server (phase 5)
└── tests/
    ├── TaskFlow.Domain.Tests/
    ├── TaskFlow.Application.Tests/
    └── TaskFlow.Api.IntegrationTests/   # WebApplicationFactory + Testcontainers
```

Dependency rule: **Api → Infrastructure → Application → Domain** (inward only).

## Angular frontend (`src/web`)

```
src/web/
├── CLAUDE.md
├── src/app/
│   ├── app.config.ts
│   ├── app.routes.ts
│   ├── core/                    # app-wide singletons
│   │   ├── auth/
│   │   ├── interceptors/
│   │   ├── api/                 # generated OpenAPI client — do not edit
│   │   ├── errors/              # ProblemDetails helpers (toProblemDetails, applyProblemToForm)
│   │   └── layout/
│   ├── shared/                  # presentational only, never calls the API
│   │   ├── ui/
│   │   ├── pipes/
│   │   ├── directives/
│   │   └── models/
│   └── features/                # lazy loaded, same shape each
│       ├── auth/
│       ├── projects/
│       │   ├── pages/           # routed (smart)
│       │   ├── components/      # presentational (dumb)
│       │   ├── data/            # *.store.ts (signals), *.service.ts
│       │   └── projects.routes.ts
│       ├── board/
│       ├── tasks/
│       └── dashboard/
├── src/environments/
├── src/styles/
└── e2e/                         # Playwright
```

## Mapping

| .NET `Application/Features/` | Angular `features/` | Spec |
|---|---|---|
| `Projects/` | `projects/` | `docs/specs/projects.md` |
| `Tasks/` | `tasks/` + `board/` | `docs/specs/tasks-board.md` |
| `Comments/` | `tasks/components/comments` | `docs/specs/task-comments.md` |
| `Dashboard/` | `dashboard/` | `docs/specs/dashboard.md` |
