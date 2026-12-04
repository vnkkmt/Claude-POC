# TaskFlow

Team task tracker. Angular SPA + ASP.NET Core Web API + SQL Server.
Purpose: a POC showing Claude Code features (skills, subagents, hooks, MCP, plugins).

## Layout

- `src/api/` — .NET 10 solution, Clean Architecture. See `src/api/CLAUDE.md`.
- `src/web/` — Angular app, feature-based. See `src/web/CLAUDE.md`.
- `docs/specs/` — one spec per feature. Start new specs from `docs/specs/_template.md`.
- `.claude/` — Claude Code setup: `commands/` (`/new-feature`), `skills/` (`dotnet-feature-slice`), `hooks/` (blocks edits to generated files), `settings.json`.
- Feature names match across backend and frontend (Projects, Tasks, Comments, Dashboard).

## Commands

- Start DB: `docker compose up -d sqlserver`
- API: `dotnet run --project src/api/src/TaskFlow.Api`
- E2E: `cd src/web && npx playwright test` (Playwright not set up yet)
- Regenerate API client after any endpoint change: `cd src/web && npm run gen:api` (added in Phase 1)

## Workflow

1. Every new feature starts in **plan mode** and gets a spec in `docs/specs/<feature>.md` before any code. Draft it with `/new-feature <description>`; no code until the spec is approved.
2. Backend first, via the `dotnet-feature-slice` skill: write failing tests, then implement, then expose the endpoint.
3. Regenerate the Angular API client, then build the UI.
4. Done means: builds pass, tests pass, spec acceptance criteria ticked, no new warnings.
5. Small commits, Conventional Commits format (`feat(tasks): ...`).

## Never

- Never edit files under `Migrations/` or `src/web/src/app/core/api/` by hand. They are generated.
- Never commit secrets, `.env`, or `appsettings.Production.json`.
- Never run destructive DB commands (`DROP`, `TRUNCATE`) outside `/db-reset` (command not created yet, so don't run them at all for now).
- Never add a new NuGet or npm package without saying why.
- Never commit unless asked. Suggest a Conventional Commit message instead.
