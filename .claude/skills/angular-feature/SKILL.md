---
name: angular-feature
description: Build or extend the frontend for a feature in src/web (TaskFlow Angular app) - feature folder (pages/, components/, data/, <area>.routes.ts), signal store with loading/error/data, service wrapping the generated API client, loading/empty/error/success UI states, typed reactive forms showing ProblemDetails errors, store spec written first. Use when asked to "build the UI for <feature>", "frontend for <feature>", "add a page/component/store", "frontend slice", or when implementing the UI part of a spec for Projects, Tasks, Board, Comments or Dashboard.
---

# Angular feature

Adds the UI for one feature (or extends one) in the TaskFlow Angular app, following the steps in order. Code for every step is in [templates.md](templates.md). Copy it and rename the `projects` / `Project` example names.

All paths below are relative to `src/web/`, and all `npm`/`npx`/`ng` commands run from `src/web/`.

## 0. Preconditions

1. Read `src/web/CLAUDE.md`. Its rules win over anything here.
2. Read the feature spec `docs/specs/<feature>.md`, especially §3 Acceptance criteria (UI), §6 API contract, §7 UI and §8 Tests. **If there is no spec, stop.** Tell the user that new features start in plan mode with a spec (from `docs/specs/_template.md`).
3. The backend for the feature must exist and its endpoints must be in OpenAPI (`dotnet-feature-slice` step 7). If they aren't, build the backend first.
4. The templates depend on two things that may not exist yet. Check them before writing any feature code:
   - **If `src/app/core/api/` has only the README** (no `services/`, no `models/`), do 0b's client setup and run `npm run gen:api` first.
   - **If `@angular/material` isn't in `package.json`**, add it first (0b), in its own commit.

   Feature code that imports from either won't compile until they exist.
5. List what you will build: routes, pages, components, store state and methods, service methods (one per endpoint used), and the error cases each form must show (400 field errors, 404, 409).

## 0b. Bootstrap (first feature only)

Check whether the shared plumbing exists. Create only what is missing, from templates.md → **Bootstrap**:

| Piece | Location |
|---|---|
| `gen:api` script + `ng-openapi-gen.json` | `package.json`, `ng-openapi-gen.json` |
| Dev proxy `/api` → `http://localhost:5008` (the API's `http` profile in `launchSettings.json`; check the port there) | new `proxy.conf.json`; `angular.json` → `serve.options.proxyConfig` |
| `apiBaseUrl: ''` in both environment files (generated paths already start with `/api`) | `src/environments/environment*.ts` |
| `ApiConfiguration` with `rootUrl: environment.apiBaseUrl`, `withComponentInputBinding()` | `src/app/app.config.ts` |
| `ProblemDetails` type, `toProblemDetails`, `problemMessage`, `applyProblemToForm` (+ spec) | `src/app/core/errors/problem-details.ts` |
| `ConfirmDialogComponent` (for destructive actions) | `src/app/shared/ui/confirm-dialog.component.ts` |
| Angular Material theme | `src/styles/styles.scss` (via `ng add`) |

Packages: per the root CLAUDE.md, **state why** for each one you add. Don't add any that's already in `package.json`.

| Package | Kind | Why |
|---|---|---|
| `ng-openapi-gen` | dev | Generates the typed `HttpClient` services and models in `core/api/` from the API's OpenAPI document. npm-only, so the frontend doesn't need .NET tooling. |
| `@angular/material` (+ `@angular/cdk`) | runtime | The UI kit `src/web/CLAUDE.md` names: form fields, buttons, spinner, paginator, dialog, snackbar. CDK also gives drag-drop for the board. |

Add Material in its own commit: `chore(web): add angular material`.

## 1. Generate the client

```bash
npm run gen:api          # the API must be running: dotnet run --project src/api/src/TaskFlow.Api
```

### 1b. Compare the template names with the generated files and adjust

The templates follow `ng-openapi-gen` conventions, but **every generated name in them is a guess**. Before copying any template, open `src/app/core/api/` and check each of these, then use what's actually there:

| Template assumes | Check in |
|---|---|
| `ProjectsService` (one service per OpenAPI tag) | `core/api/services/` |
| Method names `getProjects`, `getProjectById`, `createProject`, `updateProject`, `archiveProject` (from `.WithName`) | that service |
| Parameter shapes: query params as one object `{ page, pageSize, includeArchived }`, path `{ id }`, body `{ body }`, path + body `{ id, body }` | method signatures |
| `ProjectDto`, `CreateProjectRequest`, `PagedResultOfProjectDto` | `core/api/models/` |
| `HttpValidationProblemDetails` (for `ProblemDetails`) | `core/api/models/` |
| `ApiConfiguration` with a `rootUrl` property | `core/api/api-configuration.ts` |
| Return type of the 204 archive call (`Observable<void>`) | the service method |

Fix the templates' imports and calls to match. If a generated name is bad (e.g. a meaningless operation name), fix the endpoint metadata in the API and regenerate. Never work around it in `core/api/`.

- **Never hand-edit anything under `src/app/core/api/`.** The `protect-generated` hook blocks it. If a type or name is wrong, fix the endpoint metadata in the API and regenerate.
- Never hand-write a request/response type the client already provides.

## 2. Feature folder + routes

```
src/app/features/<area>/
├── pages/          # routed, smart: inject the store, no HttpClient
├── components/     # presentational: input()/output() only, no store, no services
├── data/           # <area>.store.ts, <area>.service.ts (+ specs)
└── <area>.routes.ts
```

- `<area>.routes.ts` default-exports the routes. A parent route with `providers: [<Area>Store]` scopes the store to the feature; child pages use `loadComponent`.
- Lazy load it from `app.routes.ts`: `{ path: '<area>', loadChildren: () => import('./features/<area>/<area>.routes') }`.
- Route params bind to `input()`s (`withComponentInputBinding()`); don't inject `ActivatedRoute` for plain params.
- Features import from `core/` and `shared/`, never from another feature. Anything two features need goes to `shared/` (presentational) or `core/` (singletons).
- Names: pages `<name>.page.ts` (class `<Name>Page`), components `<name>.component.ts`, `<area>.store.ts`, `<area>.service.ts`, all kebab-case.

## 3. Tests first (red)

Write the specs before the store and service. Create empty class shells first if needed so the specs compile.

- **Store spec** `data/<area>.store.spec.ts`: the main one. Mock the feature service with `vi.fn()` (never the generated client, never `HttpClient`). Cover:
  - `loading` is `true` while a request is pending, `false` after
  - success sets the data; an empty result makes `isEmpty()` true
  - a failure sets `error` to the ProblemDetails and leaves `isEmpty()` false
  - each mutation (create/update/archive/...) updates state on success, and on 400/409 returns the ProblemDetails without changing the list
- **Service spec** `data/<area>.service.spec.ts`: short. Each method passes the right params to the generated client.
- **Form component spec** (light): client-side validation, and that a 400/409 ProblemDetails input shows against the right field.
- Map each spec §3 UI criterion to a test, or mark it as a manual check (E2E is blocked until Playwright is set up).
- Run `npx ng test --watch=false` and **confirm the new specs fail for the expected reason** (missing behavior, not a broken import).

## 4. Service: `data/<area>.service.ts`

- `@Injectable({ providedIn: 'root' })`, stateless, `inject()` the generated service. Import it under an alias (`ProjectsService as ProjectsApi`) because the names clash.
- One method per endpoint the feature uses. Return the generated `Observable` unchanged: no `subscribe`, no `catchError`, no mapping to hand-written types.
- It's the only place in the feature that touches `core/api/`, so it's also the one mock seam for store specs.

## 5. Store: `data/<area>.store.ts`

- `@Injectable()` (no `providedIn`); provided by the feature route.
- One private `signal<State>` holding data + `loading` + `error` (+ `saving` for mutations). Expose read-only `computed`s, never the writable signal. Add derived state such as `isEmpty` as `computed`s.
- `async` methods: set `loading`, `await firstValueFrom(service...)`, then set data or `error = toProblemDetails(err)`. Always clear `loading`.
- Ignore stale responses (a request counter) when a newer load has started.
- Mutations go through one `mutate()` helper: set `saving`, return `null` on success or the `ProblemDetails` on failure so the page can pass it to the form. Update local state from the response (or reload when the server owns sort/paging).
- No `BehaviorSubject`, no `subscribe` in the store, no `HttpClient`.

## 6. Components (presentational): `components/`

- Standalone, `ChangeDetectionStrategy.OnPush`, `input()` / `output()`, `inject()`, `@if` / `@for (...; track x.id)`.
- No store or services injected. Data comes in through inputs and events go out through outputs.
- **Forms**: typed reactive forms (`NonNullableFormBuilder`). The client validators mirror the spec's limits. The form takes a `problem` input (ProblemDetails) and an `effect` calls `applyProblemToForm`: `errors` keys map to controls by name, ignoring case (`Name` → `name`), a 409 with no `errors` goes on the field you name, and anything else becomes a form-level message (`role="alert"`). Server errors clear by themselves when the user edits the field.
- Accessibility: every control has a `<mat-label>` or `aria-label`, buttons have text, errors use `mat-error` / `role="alert"`, and everything works from the keyboard (no click handlers on non-buttons).

## 7. Pages (smart): `pages/`

- Inject the store; trigger loads in `ngOnInit` (or from a route `input()` in an `effect`).
- Render **all four states**, in this order, in one `@if` chain:
  1. **loading**: `mat-progress-spinner` with an `aria-label`
  2. **error**: `problemMessage(error)` + a **Retry** button that calls the same load
  3. **empty**: a message + the primary action (e.g. "Create your first project")
  4. **success**: the data
- After a successful mutation: close the form and show a `MatSnackBar` confirmation. On failure, pass the ProblemDetails to the form's `problem` input.
- Before destructive actions (archive, delete), open `ConfirmDialogComponent` from `shared/ui/` and only call the store if the user confirms.
- To load from a route `input()`, use an `effect` that reads only the input, and call the store inside `untracked(...)`. That way, signals the store reads never re-trigger the load.

## 8. Green + done

1. `npx ng build`: zero errors, **no new warnings**.
2. `npx ng test --watch=false`: everything green, including the new specs.
3. Run the app (`npm start` with the API running) and walk the spec's UI criteria by hand, including keyboard-only. Report what you checked.
4. Tick the UI acceptance criteria in `docs/specs/<feature>.md`. Leave E2E items marked blocked until Playwright exists.
5. Suggest small Conventional Commits, e.g. `chore(web): add api client generation`, `test(projects): add projects store spec`, `feat(projects): add projects store and service`, `feat(projects): add projects list and detail pages`.

## Checklist

- [ ] `core/api/` generated and Material installed before any feature code
- [ ] Template names checked against `core/api/` and adjusted (services, methods, param shapes, models, `ApiConfiguration`)
- [ ] Client regenerated; nothing in `core/api/` hand-edited; no hand-written API types
- [ ] Folder shape `pages/ components/ data/ <area>.routes.ts`; lazy loaded from `app.routes.ts`
- [ ] Store spec written first and seen failing
- [ ] Service wraps the generated client only; store uses the service only
- [ ] Store: private signal state, `computed` reads, `loading` / `error` / data (+ `saving`), stale responses ignored
- [ ] Pages show loading, error + retry, empty, and success
- [ ] Forms typed; server 400/409 ProblemDetails shown on the right field
- [ ] Destructive actions confirmed through `ConfirmDialogComponent`
- [ ] Standalone, OnPush, `input()`/`output()`, `inject()`, `@if`/`@for` with `track` everywhere
- [ ] Components don't inject stores or services; `shared/` never calls the API
- [ ] Keyboard reachable, everything labelled
- [ ] Build clean (no new warnings), tests green, spec UI criteria ticked
- [ ] Any new npm package justified in one line
