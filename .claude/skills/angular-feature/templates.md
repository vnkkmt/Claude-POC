# angular-feature: templates

The running example is the **Projects** feature: list page, form component, store, service. Rename these for your feature:

| Placeholder | Example | Meaning |
|---|---|---|
| `<area>` | `projects` | Feature folder (plural, matches the backend `Features/<Area>`) |
| `<Area>` | `Projects` | Class prefix for the store/service |
| `<Entity>` | `Project` | Item name used in components |
| `<Dto>` | `ProjectDto` | Generated response model |

Paths are relative to `src/web/`. **Generated names** (`ProjectsService` in `core/api/services`, `ProjectDto`, `CreateProjectRequest`, `PagedResultOfProjectDto`, `HttpValidationProblemDetails`, method params) are best guesses at `ng-openapi-gen` output. So are the `{ body }` / `{ id }` parameter shapes and `ApiConfiguration`. **Do SKILL.md step 1b before copying anything:** compare them with `src/app/core/api/` and adjust to what's there.

None of this code compiles until `core/api/` has been generated and `@angular/material` is installed (SKILL.md step 0.4).

Tests run on Vitest through `ng test` (globals `describe`/`it`/`expect`, `vi` for mocks). The app is zoneless and every component is OnPush, so all UI state must be signals.

---

## Bootstrap (first feature only)

### Packages

```bash
# Client generator: typed HttpClient services + models from OpenAPI (spec projects.md §9)
npm install --save-dev ng-openapi-gen
# UI kit from src/web/CLAUDE.md; its own commit
npx ng add @angular/material --skip-confirmation --defaults
```

### `ng-openapi-gen.json`

```json
{
  "$schema": "node_modules/ng-openapi-gen/ng-openapi-gen-schema.json",
  "input": "http://localhost:5008/openapi/v1.json",
  "output": "src/app/core/api"
}
```

### `package.json` (script)

```json
"gen:api": "ng-openapi-gen"
```

The API must be running (`dotnet run --project src/api/src/TaskFlow.Api`, http profile, port 5008). Generation replaces `core/api/`, including the README. That's fine: the `protect-generated` hook still guards the folder.

### `proxy.conf.json` (new)

```json
{ "/api": { "target": "http://localhost:5008", "secure": false } }
```

The port is the `http` profile in `src/api/src/TaskFlow.Api/Properties/launchSettings.json`. Check it there; don't trust this file.

### `angular.json` (serve target)

`serve` has no `options` block today. Add one:

```json
"serve": {
  "builder": "@angular/build:dev-server",
  "options": { "proxyConfig": "proxy.conf.json" },
  "configurations": { ... unchanged ... },
  "defaultConfiguration": "development"
}
```

Requests stay same-origin in dev, so the API needs no CORS.

### `src/environments/environment.ts` and `environment.development.ts`

```ts
export const environment = {
  production: true,   // false in environment.development.ts
  // Origin of the API. '' = same origin (dev: proxy.conf.json). Generated
  // paths already start with /api, so never put '/api' here.
  apiBaseUrl: '',
};
```

### `src/app/app.config.ts`

```ts
import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { ApplicationConfig, provideBrowserGlobalErrorListeners } from '@angular/core';
import { provideRouter, withComponentInputBinding } from '@angular/router';

import { environment } from '../environments/environment';
import { routes } from './app.routes';
import { ApiConfiguration } from './core/api/api-configuration';

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideRouter(routes, withComponentInputBinding()), // route params → input()
    provideHttpClient(withInterceptors([])),
    // Overrides any server URL baked into the OpenAPI doc. '' keeps calls on the dev proxy.
    { provide: ApiConfiguration, useValue: { rootUrl: environment.apiBaseUrl } },
  ],
};
```

### `src/app/core/errors/problem-details.ts`

```ts
import { HttpErrorResponse } from '@angular/common/http';
import { FormGroup } from '@angular/forms';
import { HttpValidationProblemDetails } from '../api/models';

/** RFC 7807 body from the API. Generated type; never redeclare it by hand. */
export type ProblemDetails = HttpValidationProblemDetails;

const FALLBACK = 'Something went wrong. Please try again.';

export function toProblemDetails(err: unknown): ProblemDetails {
  if (err instanceof HttpErrorResponse) {
    let body: unknown = err.error;
    if (typeof body === 'string') {
      try { body = JSON.parse(body); } catch { body = null; }
    }
    if (body && typeof body === 'object' && ('title' in body || 'errors' in body)) {
      return { status: err.status, ...(body as ProblemDetails) };
    }
    return {
      status: err.status,
      title: err.status === 0 ? 'Cannot reach the server.' : err.statusText || FALLBACK,
    };
  }
  return { title: FALLBACK };
}

export function problemMessage(problem: ProblemDetails): string {
  return problem.detail ?? problem.title ?? FALLBACK;
}

/**
 * Puts server errors on form controls as `{ server: message }`.
 * - `errors` keys match controls by name, ignoring case (`Name` → `name`).
 * - A 409 with no `errors` goes on `conflictField`, if given.
 * Returns a form-level message for anything it couldn't place, else null.
 * Server errors clear by themselves when the user edits the control.
 */
export function applyProblemToForm(
  form: FormGroup,
  problem: ProblemDetails,
  conflictField?: string,
): string | null {
  const controlNames = Object.keys(form.controls);
  const unplaced: string[] = [];

  for (const [key, messages] of Object.entries(problem.errors ?? {})) {
    const name = controlNames.find(c => c.toLowerCase() === key.toLowerCase());
    const control = name ? form.controls[name] : null;
    if (control) {
      control.setErrors({ ...control.errors, server: messages.join(' ') });
      control.markAsTouched();
    } else {
      unplaced.push(...messages);
    }
  }

  if (!problem.errors && problem.status === 409 && conflictField && form.controls[conflictField]) {
    const control = form.controls[conflictField];
    control.setErrors({ ...control.errors, server: problemMessage(problem) });
    control.markAsTouched();
    return null;
  }

  if (unplaced.length) return unplaced.join(' ');
  return problem.errors ? null : problemMessage(problem);
}
```

### `src/app/core/errors/problem-details.spec.ts`

```ts
import { HttpErrorResponse } from '@angular/common/http';
import { FormControl, FormGroup } from '@angular/forms';
import { applyProblemToForm, toProblemDetails } from './problem-details';

describe('problem-details', () => {
  it('reads the ProblemDetails body from an HttpErrorResponse', () => {
    const err = new HttpErrorResponse({ status: 404, error: { title: 'Project.NotFound', detail: 'Not found.' } });
    expect(toProblemDetails(err)).toMatchObject({ status: 404, detail: 'Not found.' });
  });

  it('reports status 0 as unreachable', () => {
    expect(toProblemDetails(new HttpErrorResponse({ status: 0 })).title).toBe('Cannot reach the server.');
  });

  it('maps PascalCase validation keys onto camelCase controls', () => {
    const form = new FormGroup({ name: new FormControl('') });
    const message = applyProblemToForm(form, { status: 400, errors: { Name: ['Name is required.'] } });
    expect(form.controls.name.getError('server')).toBe('Name is required.');
    expect(message).toBeNull();
  });

  it('puts a 409 on the conflict field', () => {
    const form = new FormGroup({ name: new FormControl('Website') });
    applyProblemToForm(form, { status: 409, detail: "A project named 'Website' already exists." }, 'name');
    expect(form.controls.name.getError('server')).toContain('already exists');
  });
});
```

### `src/app/shared/ui/confirm-dialog.component.ts`

```ts
import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialogModule } from '@angular/material/dialog';

export interface ConfirmDialogData {
  title: string;
  message: string;
  confirmLabel?: string; // default 'Confirm'
}

/** Presentational: data in, true/false out via afterClosed(). No API calls (shared/ rule). */
@Component({
  selector: 'app-confirm-dialog',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [MatDialogModule, MatButtonModule],
  template: `
    <h2 mat-dialog-title>{{ data.title }}</h2>
    <mat-dialog-content>{{ data.message }}</mat-dialog-content>
    <mat-dialog-actions align="end">
      <button mat-button type="button" [mat-dialog-close]="false" cdkFocusInitial>Cancel</button>
      <button mat-flat-button type="button" [mat-dialog-close]="true">{{ data.confirmLabel ?? 'Confirm' }}</button>
    </mat-dialog-actions>
  `,
})
export class ConfirmDialogComponent {
  protected readonly data = inject<ConfirmDialogData>(MAT_DIALOG_DATA);
}
```

Focus starts on **Cancel** (`cdkFocusInitial`), so pressing Enter by accident doesn't confirm. Esc and a backdrop click close it with `undefined`, which counts as "no". `mat-dialog-title` gives the dialog its accessible name. Usage: see the detail page in step 7.

---

## 2. Routes

### `src/app/features/projects/projects.routes.ts`

```ts
import { Routes } from '@angular/router';
import { ProjectsStore } from './data/projects.store';

export default [
  {
    path: '',
    providers: [ProjectsStore], // one store instance per visit to the feature
    children: [
      {
        path: '',
        title: 'Projects',
        loadComponent: () => import('./pages/project-list.page').then(m => m.ProjectListPage),
      },
      {
        path: ':id',
        title: 'Project',
        loadComponent: () => import('./pages/project-detail.page').then(m => m.ProjectDetailPage),
      },
    ],
  },
] satisfies Routes;
```

### `src/app/app.routes.ts`

```ts
export const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'projects' },
  { path: 'projects', loadChildren: () => import('./features/projects/projects.routes') },
];
```

---

## 3. Tests first

### `src/app/features/projects/data/projects.store.spec.ts`

```ts
import { HttpErrorResponse } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { of, Subject, throwError } from 'rxjs';
import type { Mock } from 'vitest';
import { PagedResultOfProjectDto, ProjectDto } from '../../../core/api/models';
import { ProjectsService } from './projects.service';
import { ProjectsStore } from './projects.store';

const project = (overrides: Partial<ProjectDto> = {}): ProjectDto => ({
  id: crypto.randomUUID(),
  name: 'Website',
  description: null,
  isArchived: false,
  createdAt: '2026-12-01T00:00:00Z',
  updatedAt: '2026-12-01T00:00:00Z',
  ...overrides,
});

const pageOf = (items: ProjectDto[]): PagedResultOfProjectDto => ({
  items, page: 1, pageSize: 20, totalCount: items.length, totalPages: 1,
});

const httpError = (status: number, error: object) => throwError(() => new HttpErrorResponse({ status, error }));

describe('ProjectsStore', () => {
  let service: Record<'list' | 'get' | 'create' | 'update' | 'archive', Mock>;
  let store: ProjectsStore;

  beforeEach(() => {
    service = { list: vi.fn(), get: vi.fn(), create: vi.fn(), update: vi.fn(), archive: vi.fn() };
    TestBed.configureTestingModule({
      providers: [ProjectsStore, { provide: ProjectsService, useValue: service }],
    });
    store = TestBed.inject(ProjectsStore);
  });

  describe('load', () => {
    it('is loading while the request is pending', async () => {
      const pending = new Subject<PagedResultOfProjectDto>();
      service.list.mockReturnValue(pending);

      const done = store.load();
      expect(store.loading()).toBe(true);

      pending.next(pageOf([project()]));
      pending.complete();
      await done;
      expect(store.loading()).toBe(false);
    });

    it('sets projects and total on success', async () => {
      service.list.mockReturnValue(of(pageOf([project(), project({ name: 'Mobile' })])));

      await store.load();

      expect(store.projects()).toHaveLength(2);
      expect(store.totalCount()).toBe(2);
      expect(store.error()).toBeNull();
      expect(store.isEmpty()).toBe(false);
    });

    it('is empty when the API returns no projects', async () => {
      service.list.mockReturnValue(of(pageOf([])));

      await store.load();

      expect(store.isEmpty()).toBe(true);
    });

    it('sets error from ProblemDetails on failure', async () => {
      service.list.mockReturnValue(httpError(500, { title: 'Server error', status: 500 }));

      await store.load();

      expect(store.error()?.title).toBe('Server error');
      expect(store.loading()).toBe(false);
      expect(store.isEmpty()).toBe(false);
    });

    it('passes includeArchived and page to the service', async () => {
      service.list.mockReturnValue(of(pageOf([])));

      await store.setIncludeArchived(true);

      expect(service.list).toHaveBeenLastCalledWith({ page: 1, pageSize: 20, includeArchived: true });
    });
  });

  describe('create', () => {
    it('returns null and reloads on success', async () => {
      service.create.mockReturnValue(of(project()));
      service.list.mockReturnValue(of(pageOf([project()])));

      const problem = await store.create({ name: 'Website', description: null });

      expect(problem).toBeNull();
      expect(service.list).toHaveBeenCalled();
      expect(store.saving()).toBe(false);
    });

    it('returns the validation ProblemDetails on 400', async () => {
      service.create.mockReturnValue(httpError(400, { status: 400, errors: { Name: ['Name is required.'] } }));

      const problem = await store.create({ name: '', description: null });

      expect(problem?.errors?.['Name']).toEqual(['Name is required.']);
      expect(service.list).not.toHaveBeenCalled();
    });

    it('returns the ProblemDetails on 409', async () => {
      service.create.mockReturnValue(httpError(409, { status: 409, detail: 'Duplicate name.' }));

      const problem = await store.create({ name: 'Website', description: null });

      expect(problem?.status).toBe(409);
    });
  });

  describe('update', () => {
    it('replaces the project in the list and in selected', async () => {
      const original = project();
      service.list.mockReturnValue(of(pageOf([original])));
      await store.load();
      service.update.mockReturnValue(of({ ...original, name: 'Renamed' }));

      await store.update(original.id, { name: 'Renamed', description: null });

      expect(store.projects()[0].name).toBe('Renamed');
    });
  });

  describe('archive', () => {
    it('removes the project from the list when archived ones are hidden', async () => {
      const p = project();
      service.list.mockReturnValue(of(pageOf([p])));
      await store.load();
      service.archive.mockReturnValue(of(undefined));

      await store.archive(p.id);

      expect(store.projects()).toHaveLength(0);
      expect(store.totalCount()).toBe(0);
    });
  });
});
```

### `src/app/features/projects/data/projects.service.spec.ts`

```ts
import { TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import { ProjectsService as ProjectsApi } from '../../../core/api/services';
import { ProjectsService } from './projects.service';

describe('ProjectsService', () => {
  const api = {
    getProjects: vi.fn(() => of()),
    getProjectById: vi.fn(() => of()),
    createProject: vi.fn(() => of()),
    updateProject: vi.fn(() => of()),
    archiveProject: vi.fn(() => of()),
  };

  beforeEach(() => TestBed.configureTestingModule({ providers: [{ provide: ProjectsApi, useValue: api }] }));

  it('delegates each call to the generated client', () => {
    const service = TestBed.inject(ProjectsService);
    const body = { name: 'Website', description: null };

    service.list({ page: 2, pageSize: 10, includeArchived: true });
    service.create(body);
    service.update('id-1', body);
    service.archive('id-1');

    expect(api.getProjects).toHaveBeenCalledWith({ page: 2, pageSize: 10, includeArchived: true });
    expect(api.createProject).toHaveBeenCalledWith({ body });
    expect(api.updateProject).toHaveBeenCalledWith({ id: 'id-1', body });
    expect(api.archiveProject).toHaveBeenCalledWith({ id: 'id-1' });
  });
});
```

### `src/app/features/projects/components/project-form.component.spec.ts` (light)

```ts
import { TestBed } from '@angular/core/testing';
import { ProjectFormComponent } from './project-form.component';

describe('ProjectFormComponent', () => {
  it('shows a 409 against the name field', async () => {
    const fixture = TestBed.createComponent(ProjectFormComponent);
    fixture.componentRef.setInput('problem', { status: 409, detail: "A project named 'Website' already exists." });
    await fixture.whenStable();

    const error = (fixture.nativeElement as HTMLElement).querySelector('mat-error');
    expect(error?.textContent).toContain('already exists');
  });

  it('does not emit save when the name is blank', async () => {
    const fixture = TestBed.createComponent(ProjectFormComponent);
    const save = vi.fn();
    fixture.componentInstance.save.subscribe(save);
    await fixture.whenStable();

    (fixture.nativeElement as HTMLElement).querySelector<HTMLButtonElement>('button[type=submit]')!.click();

    expect(save).not.toHaveBeenCalled();
  });
});
```

---

## 4. Service: `src/app/features/projects/data/projects.service.ts`

```ts
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { CreateProjectRequest, PagedResultOfProjectDto, ProjectDto } from '../../../core/api/models';
import { ProjectsService as ProjectsApi } from '../../../core/api/services';

/** Create and update share a body shape (spec §6). */
export type ProjectInput = CreateProjectRequest;

export interface ProjectListParams {
  page: number;
  pageSize: number;
  includeArchived: boolean;
}

/** Thin wrapper over the generated client: the feature's only door to core/api. */
@Injectable({ providedIn: 'root' })
export class ProjectsService {
  private readonly api = inject(ProjectsApi);

  list(params: ProjectListParams): Observable<PagedResultOfProjectDto> {
    return this.api.getProjects(params);
  }

  get(id: string): Observable<ProjectDto> {
    return this.api.getProjectById({ id });
  }

  create(body: ProjectInput): Observable<ProjectDto> {
    return this.api.createProject({ body });
  }

  update(id: string, body: ProjectInput): Observable<ProjectDto> {
    return this.api.updateProject({ id, body });
  }

  archive(id: string): Observable<void> {
    return this.api.archiveProject({ id });
  }
}
```

---

## 5. Store: `src/app/features/projects/data/projects.store.ts`

```ts
import { computed, inject, Injectable, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { ProjectDto } from '../../../core/api/models';
import { ProblemDetails, toProblemDetails } from '../../../core/errors/problem-details';
import { ProjectInput, ProjectsService } from './projects.service';

interface ProjectsState {
  items: ProjectDto[];
  page: number;
  pageSize: number;
  totalCount: number;
  includeArchived: boolean;
  selected: ProjectDto | null;
  loading: boolean;
  saving: boolean;
  error: ProblemDetails | null;
}

const initialState: ProjectsState = {
  items: [],
  page: 1,
  pageSize: 20,
  totalCount: 0,
  includeArchived: false,
  selected: null,
  loading: false,
  saving: false,
  error: null,
};

/** Provided by projects.routes.ts, not root: state lives as long as the feature. */
@Injectable()
export class ProjectsStore {
  private readonly service = inject(ProjectsService);
  private readonly state = signal(initialState);
  private requestId = 0;

  // Reads: computed only. Never expose the writable signal.
  readonly projects = computed(() => this.state().items);
  readonly page = computed(() => this.state().page);
  readonly pageSize = computed(() => this.state().pageSize);
  readonly totalCount = computed(() => this.state().totalCount);
  readonly includeArchived = computed(() => this.state().includeArchived);
  readonly selected = computed(() => this.state().selected);
  readonly loading = computed(() => this.state().loading);
  readonly saving = computed(() => this.state().saving);
  readonly error = computed(() => this.state().error);
  readonly isEmpty = computed(() => {
    const s = this.state();
    return !s.loading && !s.error && s.items.length === 0;
  });

  async load(page = this.state().page): Promise<void> {
    const id = ++this.requestId;
    this.patch({ loading: true, error: null, page });
    const { pageSize, includeArchived } = this.state();
    try {
      const result = await firstValueFrom(this.service.list({ page, pageSize, includeArchived }));
      if (id !== this.requestId) return; // a newer load started; drop this one
      this.patch({ items: result.items, totalCount: result.totalCount, loading: false });
    } catch (err) {
      if (id !== this.requestId) return;
      this.patch({ error: toProblemDetails(err), loading: false });
    }
  }

  setIncludeArchived(includeArchived: boolean): Promise<void> {
    this.patch({ includeArchived });
    return this.load(1);
  }

  async loadOne(projectId: string): Promise<void> {
    this.patch({ loading: true, error: null, selected: null });
    try {
      const selected = await firstValueFrom(this.service.get(projectId));
      this.patch({ selected, loading: false });
    } catch (err) {
      this.patch({ error: toProblemDetails(err), loading: false });
    }
  }

  /** Returns null on success, or the ProblemDetails for the form to show. */
  create(input: ProjectInput): Promise<ProblemDetails | null> {
    return this.mutate(async () => {
      await firstValueFrom(this.service.create(input));
      await this.load(1); // server owns sort + paging, so re-read
    });
  }

  update(projectId: string, input: ProjectInput): Promise<ProblemDetails | null> {
    return this.mutate(async () => {
      const updated = await firstValueFrom(this.service.update(projectId, input));
      this.state.update(s => ({
        ...s,
        items: s.items.map(p => (p.id === updated.id ? updated : p)),
        selected: s.selected?.id === updated.id ? updated : s.selected,
      }));
    });
  }

  archive(projectId: string): Promise<ProblemDetails | null> {
    return this.mutate(async () => {
      await firstValueFrom(this.service.archive(projectId), { defaultValue: undefined }); // 204: no body
      this.state.update(s => ({
        ...s,
        items: s.includeArchived
          ? s.items.map(p => (p.id === projectId ? { ...p, isArchived: true } : p))
          : s.items.filter(p => p.id !== projectId),
        totalCount: s.includeArchived ? s.totalCount : s.totalCount - 1,
        selected: s.selected?.id === projectId ? { ...s.selected, isArchived: true } : s.selected,
      }));
    });
  }

  private async mutate(action: () => Promise<void>): Promise<ProblemDetails | null> {
    this.patch({ saving: true });
    try {
      await action();
      return null;
    } catch (err) {
      return toProblemDetails(err);
    } finally {
      this.patch({ saving: false });
    }
  }

  private patch(partial: Partial<ProjectsState>): void {
    this.state.update(s => ({ ...s, ...partial }));
  }
}
```

---

## 6. Components (presentational)

### `src/app/features/projects/components/project-form.component.ts`

```ts
import { ChangeDetectionStrategy, Component, effect, inject, input, output, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { ProjectDto } from '../../../core/api/models';
import { applyProblemToForm, ProblemDetails } from '../../../core/errors/problem-details';
import { ProjectInput } from '../data/projects.service';

@Component({
  selector: 'app-project-form',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [ReactiveFormsModule, MatFormFieldModule, MatInputModule, MatButtonModule],
  template: `
    <form [formGroup]="form" (ngSubmit)="submit()" novalidate>
      @if (formError(); as message) {
        <p class="form-error" role="alert">{{ message }}</p>
      }

      <mat-form-field>
        <mat-label>Name</mat-label>
        <input matInput formControlName="name" required />
        @if (form.controls.name.hasError('required') || form.controls.name.hasError('pattern')) {
          <mat-error>Name is required.</mat-error>
        } @else if (form.controls.name.hasError('maxlength')) {
          <mat-error>Name must be 100 characters or fewer.</mat-error>
        } @else if (form.controls.name.getError('server'); as message) {
          <mat-error>{{ message }}</mat-error>
        }
      </mat-form-field>

      <mat-form-field>
        <mat-label>Description</mat-label>
        <textarea matInput formControlName="description" rows="3"></textarea>
        @if (form.controls.description.hasError('maxlength')) {
          <mat-error>Description must be 2000 characters or fewer.</mat-error>
        } @else if (form.controls.description.getError('server'); as message) {
          <mat-error>{{ message }}</mat-error>
        }
      </mat-form-field>

      <button mat-flat-button type="submit" [disabled]="saving()">Save</button>
      <button mat-button type="button" (click)="cancelled.emit()">Cancel</button>
    </form>
  `,
})
export class ProjectFormComponent {
  readonly project = input<ProjectDto | null>(null); // null = create
  readonly problem = input<ProblemDetails | null>(null);
  readonly saving = input(false);
  readonly save = output<ProjectInput>();
  readonly cancelled = output<void>();

  protected readonly formError = signal<string | null>(null);
  protected readonly form = inject(NonNullableFormBuilder).group({
    name: ['', [Validators.required, Validators.pattern(/\S/), Validators.maxLength(100)]],
    description: ['', Validators.maxLength(2000)],
  });

  constructor() {
    effect(() => {
      const p = this.project();
      this.form.reset({ name: p?.name ?? '', description: p?.description ?? '' });
    });
    effect(() => {
      const problem = this.problem();
      this.formError.set(problem ? applyProblemToForm(this.form, problem, 'name') : null);
    });
  }

  protected submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    const { name, description } = this.form.getRawValue();
    this.save.emit({ name: name.trim(), description: description.trim() || null });
  }
}
```

### `src/app/features/projects/components/project-card.component.ts`

```ts
import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ProjectDto } from '../../../core/api/models';

@Component({
  selector: 'app-project-card',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterLink],
  template: `
    <a [routerLink]="[project().id]">{{ project().name }}</a>
    @if (project().isArchived) { <span class="badge">Archived</span> }
    @if (project().description; as description) { <p>{{ description }}</p> }
  `,
})
export class ProjectCardComponent {
  readonly project = input.required<ProjectDto>();
}
```

---

## 7. Pages (smart)

### `src/app/features/projects/pages/project-list.page.ts`

```ts
import { ChangeDetectionStrategy, Component, inject, OnInit, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatPaginatorModule } from '@angular/material/paginator';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatSlideToggleModule } from '@angular/material/slide-toggle';
import { MatSnackBar } from '@angular/material/snack-bar';
import { ProblemDetails, problemMessage } from '../../../core/errors/problem-details';
import { ProjectCardComponent } from '../components/project-card.component';
import { ProjectFormComponent } from '../components/project-form.component';
import { ProjectsStore } from '../data/projects.store';
import { ProjectInput } from '../data/projects.service';

@Component({
  selector: 'app-project-list-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    MatButtonModule, MatPaginatorModule, MatProgressSpinnerModule, MatSlideToggleModule,
    ProjectCardComponent, ProjectFormComponent,
  ],
  template: `
    <header>
      <h1>Projects</h1>
      <mat-slide-toggle
        [checked]="store.includeArchived()"
        (change)="store.setIncludeArchived($event.checked)">Show archived</mat-slide-toggle>
      <button mat-flat-button type="button" (click)="openCreate()">New project</button>
    </header>

    @if (creating()) {
      <app-project-form
        [problem]="createProblem()"
        [saving]="store.saving()"
        (save)="create($event)"
        (cancelled)="creating.set(false)" />
    }

    @if (store.loading()) {
      <mat-progress-spinner mode="indeterminate" diameter="40" aria-label="Loading projects" />
    } @else if (store.error(); as error) {
      <div role="alert">
        <p>{{ problemMessage(error) }}</p>
        <button mat-stroked-button type="button" (click)="store.load()">Retry</button>
      </div>
    } @else if (store.isEmpty()) {
      <p>{{ store.includeArchived() ? 'No archived projects.' : 'No projects yet.' }}</p>
      <button mat-flat-button type="button" (click)="openCreate()">Create your first project</button>
    } @else {
      <ul>
        @for (project of store.projects(); track project.id) {
          <li><app-project-card [project]="project" /></li>
        }
      </ul>
      <mat-paginator
        [length]="store.totalCount()"
        [pageIndex]="store.page() - 1"
        [pageSize]="store.pageSize()"
        [hidePageSize]="true"
        (page)="store.load($event.pageIndex + 1)"
        aria-label="Select page of projects" />
    }
  `,
})
export class ProjectListPage implements OnInit {
  protected readonly store = inject(ProjectsStore);
  private readonly snackBar = inject(MatSnackBar);

  protected readonly creating = signal(false);
  protected readonly createProblem = signal<ProblemDetails | null>(null);
  protected readonly problemMessage = problemMessage;

  ngOnInit(): void {
    void this.store.load();
  }

  protected openCreate(): void {
    this.createProblem.set(null);
    this.creating.set(true);
  }

  protected async create(input: ProjectInput): Promise<void> {
    const problem = await this.store.create(input);
    this.createProblem.set(problem);
    if (!problem) {
      this.creating.set(false);
      this.snackBar.open('Project created', undefined, { duration: 3000 });
    }
  }
}
```

### `src/app/features/projects/pages/project-detail.page.ts` (shape)

```ts
import { ChangeDetectionStrategy, Component, effect, inject, input, untracked } from '@angular/core';
import { MatDialog } from '@angular/material/dialog';
import { MatSnackBar } from '@angular/material/snack-bar';
import { firstValueFrom } from 'rxjs';
import { problemMessage } from '../../../core/errors/problem-details';
import { ConfirmDialogComponent, ConfirmDialogData } from '../../../shared/ui/confirm-dialog.component';
import { ProjectsStore } from '../data/projects.store';

@Component({
  selector: 'app-project-detail-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [/* Material modules, ProjectFormComponent, RouterLink */],
  template: `<!-- same four-state @if chain as the list page, on store.selected() -->`,
})
export class ProjectDetailPage {
  readonly id = input.required<string>(); // bound from :id by withComponentInputBinding()
  protected readonly store = inject(ProjectsStore);
  private readonly dialog = inject(MatDialog);
  private readonly snackBar = inject(MatSnackBar);

  constructor() {
    effect(() => {
      const id = this.id();                          // the only dependency
      untracked(() => void this.store.loadOne(id));  // store signal reads don't re-trigger
    });
  }

  protected async archive(): Promise<void> {
    const project = this.store.selected();
    if (!project) return;

    const confirmed = await firstValueFrom(
      this.dialog
        .open<ConfirmDialogComponent, ConfirmDialogData, boolean>(ConfirmDialogComponent, {
          data: {
            title: 'Archive project?',
            message: `"${project.name}" will be hidden from the list and become read-only.`,
            confirmLabel: 'Archive',
          },
        })
        .afterClosed(),
    );
    if (!confirmed) return;

    const problem = await this.store.archive(project.id);
    this.snackBar.open(problem ? problemMessage(problem) : 'Project archived', undefined, { duration: 3000 });
  }
}
```

The template uses the same four-state `@if` chain on `store.selected()` (a 404 shows up as `error`, with a link back to the list). Edit reuses `<app-project-form [project]="store.selected()" ...>`. The Archive button is hidden when `selected().isArchived`.
