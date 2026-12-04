# Frontend (Angular) rules

## Structure

- `core/` = app-wide singletons (auth, interceptors, layout, generated API client). Features may import from core; core never imports from features.
- `core/errors/` = ProblemDetails type (re-exported from the generated client) and helpers that turn HTTP errors into messages and form errors. Features use it; it never imports from features.
- `shared/` = presentational and reusable only. Never inject API services here.
- `features/<area>/` always has: `pages/` (routed, smart), `components/` (inputs/outputs only), `data/` (store + service), `<area>.routes.ts`.
- Every feature is lazy loaded from `app.routes.ts`.

## Conventions

- Standalone components only. No NgModules.
- State: signals (`signal`, `computed`) in a `*.store.ts` per feature. No BehaviorSubject stores.
- Use `input()` / `output()` functions, new control flow (`@if`, `@for` with `track`), and `inject()` instead of constructor injection.
- `ChangeDetectionStrategy.OnPush` on every component.
- HTTP only through the generated client in `core/api/` (wrapped by the feature's `*.service.ts`). Never hand-write request/response types that the client already provides.
- Typed reactive forms. Show server validation errors from `ProblemDetails`.
- UI: Angular Material; drag-drop via `@angular/cdk/drag-drop` (board feature).
- File names: kebab-case, `<name>.component.ts`, `<name>.page.ts` (routed pages), `<name>.store.ts`, `<name>.service.ts`.

## Tests

- Unit tests sit next to the code as `*.spec.ts`. Test stores and services; keep component tests light.
- E2E in `e2e/` with Playwright. One spec per user journey (login, create task, move card).
- Accessibility: every interactive element is keyboard reachable and labelled.
