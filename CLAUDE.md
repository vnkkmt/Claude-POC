# TaskFlow

Team task tracker. Angular SPA + ASP.NET Core Web API + SQL Server.
Purpose: a POC showing Claude Code features (skills, subagents, hooks, MCP, plugins).

## Layout
- `src/api/` — .NET 10 solution, Clean Architecture. See `src/api/CLAUDE.md`.
- `src/web/` — Angular app, feature-based. See `src/web/CLAUDE.md`.
- `docs/specs/` — one spec per feature. Start new specs from `docs/specs/_template.md`.
- `docs/adr/` — architecture decisions.
- `db/seed/` — seed data scripts.
- Feature names match across backend and frontend (Projects, Tasks, Comments, Dashboard).

## Commands
- Start DB: `docker compose up -d sqlserver`
- API: `dotnet run --project src/api/src/TaskFlow.Api`
- Web: `cd src/web && npm start`
- Backend tests: `dotnet test src/api`
- Frontend tests: `cd src/web && npm test`
- E2E: `cd src/web && npx playwright test`
- Regenerate API client after any endpoint change: `cd src/web && npm run gen:api`

## Workflow
1. Every new feature starts in **plan mode** and gets a spec in `docs/specs/<feature>.md` before any code.
2. Backend first: write failing tests, then implement, then expose the endpoint.
3. Regenerate the Angular API client, then build the UI.
4. Done means: builds pass, tests pass, spec acceptance criteria ticked, no new warnings.
5. Small commits, Conventional Commits format (`feat(tasks): ...`).

## Never
- Never edit files under `Migrations/` or `src/web/src/app/core/api/` by hand. They are generated.
- Never commit secrets, `.env`, or `appsettings.Production.json`.
- Never run destructive DB commands (`DROP`, `TRUNCATE`) outside `/db-reset`.
- Never add a new NuGet or npm package without saying why.
