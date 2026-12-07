# Spec: Projects

- **Status:** Done
- **Phase:** Phase 1
- **Areas:** API `Features/Projects` · Web `features/projects`

## 1. Intent

Projects are the top-level container in TaskFlow: every task belongs to one (see `tasks-board.md`). This feature lets a team create, list, view, edit and archive projects so later features (board, comments, dashboard) have something to hang off. It is also the first vertical slice, so it brings in the shared backend plumbing and the generated Angular client.

## 2. User stories

- As a team member, I want to create a project with a name and optional description so that I can group related tasks.
- As a team member, I want to see a paged list of projects so that I can find the one I'm working on.
- As a team member, I want to open a project and edit its name or description so that it stays accurate.
- As a team member, I want to archive a project that's finished so that it no longer clutters the list, without losing it.

## 3. Acceptance criteria

**Create**

- [x] Given a valid name (1–100 chars after trimming) and an optional description (≤ 2000 chars), when I `POST /api/projects`, then I get `201` with a `Location` header and the `ProjectDto`, and `IsArchived` is `false`.
- [x] Given leading/trailing whitespace in name or description, when I create the project, then the stored values are trimmed.
- [x] Given an empty/whitespace name, a name over 100 chars, or a description over 2000 chars, when I create, then I get `400` `ValidationProblem` with an error keyed on the offending field.
- [x] Given a project named "Website" already exists (archived or not), when I create another named "Website", then I get `409` ProblemDetails and nothing is saved.
- [x] Given two create requests for the same new name arrive at the same time, when both pass the uniqueness check, then one gets `201` and the other gets `409` (from the unique-index violation), never a `500`.
- [x] Given a newly created project, when it is returned, then `updatedAt` equals `createdAt` (non-null).

**List**

- [x] Given several projects, when I `GET /api/projects?page=1&pageSize=10`, then I get `200` with `PagedResult<ProjectDto>` sorted by name ascending and correct `TotalCount`.
- [x] Given some archived projects, when I list without `includeArchived`, then archived projects are excluded; with `includeArchived=true` they are included.
- [x] Given `page < 1` or `pageSize` outside 1–100, when I list, then I get `400` `ValidationProblem`.

**Get by id**

- [x] Given an existing project, when I `GET /api/projects/{id}`, then I get `200` with its `ProjectDto` (archived projects included).
- [x] Given an unknown id, when I get it, then I get `404` ProblemDetails.

**Update**

- [x] Given an existing, non-archived project, when I `PUT /api/projects/{id}` with a valid name and description, then I get `200` with the updated `ProjectDto`.
- [x] Given invalid name/description (same rules as create), when I update, then I get `400` `ValidationProblem`.
- [x] Given another project already uses the new name, when I update, then I get `409`.
- [x] Given an unknown id, when I update, then I get `404`.
- [x] Given an archived project, when I update it, then I get `409` (archived projects are read-only).

**Archive**

- [x] Given an existing project, when I `POST /api/projects/{id}/archive`, then I get `204` and it is marked archived.
- [x] Given an already-archived project, when I archive it again, then I get `204` (idempotent; nothing changes).
- [x] Given an unknown id, when I archive, then I get `404`.

**UI**

- [x] Given I open `/projects`, when data loads, then I see the project list with a loading indicator first, an empty state if there are none, and an error message with retry if the request fails.
- [x] Given I submit the create form with an invalid or duplicate name, then the server's ProblemDetails message is shown against the name field.
- [x] Given I create, edit or archive a project, then the list reflects the change without a full page reload.
- [x] All interactive elements are keyboard reachable and labelled.

_Not verified yet: the paginator (fewer than 20 projects in the test data). E2E (§8) is still blocked on Playwright._

## 4. Out of scope

- Hard delete of projects. It needs cascade rules for tasks, which come later.
- Unarchive / restore (no demo value yet).
- Search, filtering (other than `includeArchived`) and custom sort.
- Project membership, roles, ownership and per-project permissions. No ownership concept is added now.
- Authentication/authorization. The endpoints are anonymous in Phase 1; auth is its own feature, next.
- Optimistic concurrency on `Project` (RowVersion applies to `TaskItem` only); last write wins.
- Task counts or other aggregates on `ProjectDto` (Dashboard feature).
- Activity log entries for project changes (interceptor work belongs to a later phase).

## 5. Data changes

| Entity                             | Change                                                                                                                                                                                                                        | Migration name |
| ---------------------------------- | ----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | -------------- |
| `Project` (new, `AuditableEntity`) | `Id` Guid (v7) PK; `Name` nvarchar(100) required, unique index; `Description` nvarchar(2000) null; `IsArchived` bit not null default `false`; `CreatedAt`, `UpdatedAt` datetimeoffset (set by interceptor). Table `Projects`. | `AddProjects`  |

Notes:

- **Audit fields on insert:** `AuditableEntityInterceptor` sets **both** `CreatedAt` and `UpdatedAt` to the same timestamp when a row is added, and only `UpdatedAt` on modify. That is why `UpdatedAt` is non-nullable in the column and in `ProjectDto`. (The skill template's interceptor already does this; implementation must keep it.)
- **Uniqueness:** relies on SQL Server's default case-insensitive collation, so "website" conflicts with "Website". Archived projects keep their name reserved. The handler checks uniqueness first and returns `409`. The unique index is the backstop for races: in `CreateProject` and `UpdateProject`, a `DbUpdateException` caused by a unique-index violation on `Name` (SQL Server error 2601/2627) is caught and mapped to `Error.Conflict` → `409`, never a `500`. Other `DbUpdateException`s are not swallowed.

## 6. API contract

`ProjectDto` = `{ id: Guid, name: string, description: string | null, isArchived: bool, createdAt: DateTimeOffset, updatedAt: DateTimeOffset }`
`PagedResult<T>` = `{ items: T[], page, pageSize, totalCount, totalPages }`
All errors are RFC 7807 ProblemDetails; 400 is a `ValidationProblem` with `errors` keyed by field. A duplicate name returns 409 whether the handler's pre-check or the unique index catches it (see §5).

| Method | Route                             | Request                                                                                        | Response                      | Errors        |
| ------ | --------------------------------- | ---------------------------------------------------------------------------------------------- | ----------------------------- | ------------- |
| GET    | `/api/projects`                   | query: `page` (default 1), `pageSize` (default 20, max 100), `includeArchived` (default false) | `200 PagedResult<ProjectDto>` | 400           |
| GET    | `/api/projects/{id:guid}`         | —                                                                                              | `200 ProjectDto`              | 404           |
| POST   | `/api/projects`                   | `CreateProjectRequest { name, description? }`                                                  | `201 ProjectDto` + `Location` | 400, 409      |
| PUT    | `/api/projects/{id:guid}`         | `UpdateProjectRequest { name, description? }`                                                  | `200 ProjectDto`              | 400, 404, 409 |
| POST   | `/api/projects/{id:guid}/archive` | —                                                                                              | `204`                         | 404           |

Endpoint names (drive the generated client): `GetProjects`, `GetProjectById`, `CreateProject`, `UpdateProject`, `ArchiveProject`.
Use cases: `Commands/CreateProject`, `Commands/UpdateProject`, `Commands/ArchiveProject`, `Queries/GetProjects`, `Queries/GetProjectById`.

## 7. UI

Under `src/web/src/app/features/projects/`, lazy loaded at `/projects` from `app.routes.ts`:

- `pages/project-list.page` — paged list, "Show archived" toggle, "New project" action.
- `pages/project-detail.page` (`/projects/:id`) — shows the project; edit and archive actions. Becomes the entry point to the board later.
- `components/project-form.component` — typed reactive form (name, description) for create and edit; inputs/outputs only; displays server field errors.
- `components/project-card.component` (or table row) — presentational item.
- `data/projects.service.ts` — wraps the generated client from `core/api/`.
- `data/projects.store.ts` — signals: `projects`, `page`, `totalCount`, `includeArchived`, `loading`, `error`, `selected`.
- States: **loading** (spinner/skeleton), **empty** ("No projects yet" + create CTA; "No archived projects" variant), **error** (message from ProblemDetails + retry), **success** (list/detail; snackbar on create/update/archive).
- Archive asks for confirmation (a Material dialog) before calling the API.
- UI kit: Angular Material per `src/web/CLAUDE.md`. Not installed yet; it is added at the start of the frontend step as its own commit (`chore(web): add angular material`). Why: it is the UI kit `src/web/CLAUDE.md` prescribes, and it gives the form fields, table, dialog and snackbar this feature needs.

## 8. Tests

- **Backend unit** (`TaskFlow.Application.Tests/Features/Projects/`):
  - `CreateProjectHandlerTests`: valid → persisted + trimmed, `UpdatedAt == CreatedAt`; duplicate name (incl. archived) → Conflict.
  - `UpdateProjectHandlerTests`: valid → updated; unknown → NotFound; duplicate name → Conflict; archived → Conflict.
  - `ArchiveProjectHandlerTests`: archives; already archived → success; unknown → NotFound.
  - `GetProjectsHandlerTests`: sorted by name, paging, excludes/includes archived.
  - `GetProjectByIdHandlerTests`: found; unknown → NotFound.
  - Validator tests for `CreateProject`, `UpdateProject`, `GetProjects` (empty/whitespace/101-char name, 2001-char description, page/pageSize bounds).
- **Backend integration** (`TaskFlow.Api.IntegrationTests/Projects/ProjectsEndpointsTests.cs`): one test per row in §6 covering status codes and body shape: 201 + Location, 400 ValidationProblem shape, 404, 409, 204, paged list.
  - `CreateProject_ConcurrentDuplicateNames_ReturnsOneCreatedAndOneConflict`: fire two POSTs with the same unique name in parallel, then assert exactly one 201, one 409 and no 500. The index-violation path needs real SQL Server, so this test is integration-only. The race may not happen on every run, so send several parallel pairs (each with its own unique name) and assert that no request returns a 500.
- **Frontend unit**: `projects.store.spec.ts` (load success/error/empty, create/update/archive update state), `projects.service.spec.ts` (delegates to generated client), light `project-form.component.spec.ts` (validation + server error mapping).
- **E2E journey** (`e2e/projects.spec.ts`): create project → see it in list → edit name → archive → hidden by default, visible with "Show archived". **Blocked:** Playwright setup is deferred to the board feature. This item stays marked blocked until then and does not count against "done" for this feature.

Every §3 criterion maps to at least one of the above. Until E2E is unblocked, the UI criteria are covered by the store/form specs plus a manual check.

## 9. Claude execution plan

- **Skills:** `dotnet-feature-slice` for the backend, including its **0b Bootstrap** step (this is the first slice: Result/Error, PagedResult, ValidationBehavior, DbContext, interceptor, ProblemDetails wiring, test fixtures, NuGet packages with a reason each). Order: entity + config → `AddProjects` migration (review SQL) → failing tests → handlers/validators → endpoints.
- **Then:** set up `npm run gen:api` with **`ng-openapi-gen`** (dev dependency). Why: it is npm-only and generates Angular `HttpClient` services, with no .NET tooling needed on the frontend side (NSwag was the alternative). Regenerate the client, add Angular Material (own commit), then build `features/projects`.
- **Subagents:** optional `Explore` for read-only checks; none required for this size. A code review pass (`/code-review`) before commit.
- **MCP checks:** none configured yet (`.mcp.json` absent). If a SQL MCP is added, use it to confirm the `Projects` table/index; if Playwright MCP is added, use it to walk the UI journey.
- **Hooks:** `protect-generated` stops hand edits to `Migrations/` and `core/api/`.
- **Commits:** e.g. `feat(projects): add Project entity and AddProjects migration`, `test(projects): ...`, `feat(projects): add projects endpoints`, `chore(web): add api client generation`, `chore(web): add angular material`, `feat(projects): add projects list and detail pages`.

## 10. Open questions

Resolved in review (2026-12-03):

- Hard delete: no, archive only (§4).
- Unarchive: not in this feature (§4).
- Archived projects: read-only, update → 409 (§3).
- Name uniqueness: includes archived projects, case-insensitive (§5).
- Auth: anonymous in Phase 1, no ownership; auth is its own feature, next (§4).
- Limits: name 100, description 2000 (§3, §5).
- Routes: `PUT /{id}` for update, `POST /{id}/archive` for archive (§6).
- Angular Material: added in the frontend step as its own commit. Playwright: deferred to the board feature; E2E stays blocked (§7, §8).
- Client generator: `ng-openapi-gen` (§9).
- Re-archiving: idempotent, returns `204` (§3).
- Archive confirmation: yes, the UI confirms before archiving (§7).

None remaining.

## 11. Follow-ups

- **Query parameter casing:** `GET /api/projects` takes `Page`, `PageSize` and `IncludeArchived` in PascalCase, because they come from the `[AsParameters]` record. The generated client (`GetProjects$Params`) and `projects.service.ts` follow that. Switch to camelCase (`page`, `pageSize`, `includeArchived`) in a later backend change, as §6 specifies, then regenerate the client.
