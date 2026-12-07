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

const pageOf = (items: ProjectDto[], totalCount: number | string = items.length): PagedResultOfProjectDto => ({
  items,
  page: 1,
  pageSize: 20,
  totalCount,
  totalPages: 1,
});

const httpError = (status: number, error: object) =>
  throwError(() => new HttpErrorResponse({ status, error }));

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

  /** Loads a first page so mutation tests start from a known list. */
  async function seed(items: ProjectDto[]): Promise<void> {
    service.list.mockReturnValue(of(pageOf(items)));
    await store.load();
  }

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
      await seed([project(), project({ name: 'Mobile' })]);

      expect(store.projects()).toHaveLength(2);
      expect(store.totalCount()).toBe(2);
      expect(store.error()).toBeNull();
      expect(store.isEmpty()).toBe(false);
    });

    it('converts a string totalCount from the generated type to a number', async () => {
      service.list.mockReturnValue(of(pageOf([project()], '42')));

      await store.load();

      expect(store.totalCount()).toBe(42);
    });

    it('is empty when the API returns no projects', async () => {
      await seed([]);

      expect(store.isEmpty()).toBe(true);
    });

    it('sets error from ProblemDetails on failure and is not empty', async () => {
      service.list.mockReturnValue(httpError(500, { title: 'Server error', status: 500 }));

      await store.load();

      expect(store.error()?.title).toBe('Server error');
      expect(store.loading()).toBe(false);
      expect(store.isEmpty()).toBe(false);
    });

    it('ignores a stale response when a newer load has started', async () => {
      const first = new Subject<PagedResultOfProjectDto>();
      const second = new Subject<PagedResultOfProjectDto>();
      service.list.mockReturnValueOnce(first).mockReturnValueOnce(second);

      const a = store.load(1);
      const b = store.load(2);
      second.next(pageOf([project({ name: 'Newer' })]));
      second.complete();
      first.next(pageOf([project({ name: 'Stale' })]));
      first.complete();
      await Promise.all([a, b]);

      expect(store.projects().map((p) => p.name)).toEqual(['Newer']);
      expect(store.page()).toBe(2);
    });

    it('passes includeArchived and resets to page 1', async () => {
      service.list.mockReturnValue(of(pageOf([])));
      await store.load(3);

      await store.setIncludeArchived(true);

      expect(store.includeArchived()).toBe(true);
      expect(service.list).toHaveBeenLastCalledWith({ page: 1, pageSize: 20, includeArchived: true });
    });
  });

  describe('loadOne', () => {
    it('sets selected on success', async () => {
      const p = project();
      service.get.mockReturnValue(of(p));

      await store.loadOne(p.id);

      expect(service.get).toHaveBeenCalledWith(p.id);
      expect(store.selected()).toEqual(p);
      expect(store.loading()).toBe(false);
    });

    it('sets error on 404', async () => {
      service.get.mockReturnValue(httpError(404, { status: 404, title: 'Project.NotFound' }));

      await store.loadOne('missing');

      expect(store.selected()).toBeNull();
      expect(store.error()?.status).toBe(404);
    });

    it('ignores a stale response when a newer loadOne has started', async () => {
      const first = new Subject<ProjectDto>();
      const second = new Subject<ProjectDto>();
      service.get.mockReturnValueOnce(first).mockReturnValueOnce(second);

      const a = store.loadOne('id-1');
      const b = store.loadOne('id-2');
      second.next(project({ id: 'id-2', name: 'Newer' }));
      second.complete();
      first.next(project({ id: 'id-1', name: 'Stale' }));
      first.complete();
      await Promise.all([a, b]);

      expect(store.selected()?.name).toBe('Newer');
      expect(store.loading()).toBe(false);
    });
  });

  describe('create', () => {
    it('returns null and reloads page 1 on success', async () => {
      service.create.mockReturnValue(of(project()));
      service.list.mockReturnValue(of(pageOf([project()])));

      const problem = await store.create({ name: 'Website', description: null });

      expect(problem).toBeNull();
      expect(service.create).toHaveBeenCalledWith({ name: 'Website', description: null });
      expect(service.list).toHaveBeenCalledWith(expect.objectContaining({ page: 1 }));
      expect(store.projects()).toHaveLength(1);
      expect(store.saving()).toBe(false);
    });

    it('is saving while the request is pending', async () => {
      const pending = new Subject<ProjectDto>();
      service.create.mockReturnValue(pending);
      service.list.mockReturnValue(of(pageOf([])));

      const done = store.create({ name: 'Website', description: null });
      expect(store.saving()).toBe(true);

      pending.next(project());
      pending.complete();
      await done;
      expect(store.saving()).toBe(false);
    });

    it('returns the validation ProblemDetails on 400 without reloading', async () => {
      service.create.mockReturnValue(
        httpError(400, { status: 400, errors: { Name: ['Name is required.'] } }),
      );

      const problem = await store.create({ name: '', description: null });

      expect(problem?.errors?.['Name']).toEqual(['Name is required.']);
      expect(service.list).not.toHaveBeenCalled();
      expect(store.saving()).toBe(false);
    });

    it('returns the ProblemDetails on 409 and leaves the list unchanged', async () => {
      const existing = project();
      await seed([existing]);
      service.create.mockReturnValue(httpError(409, { status: 409, detail: 'Duplicate name.' }));

      const problem = await store.create({ name: 'Website', description: null });

      expect(problem?.status).toBe(409);
      expect(store.projects()).toEqual([existing]);
    });
  });

  describe('update', () => {
    it('replaces the project in the list and in selected', async () => {
      const original = project();
      await seed([original]);
      service.get.mockReturnValue(of(original));
      await store.loadOne(original.id);
      service.update.mockReturnValue(of({ ...original, name: 'Renamed' }));

      const problem = await store.update(original.id, { name: 'Renamed', description: null });

      expect(problem).toBeNull();
      expect(service.update).toHaveBeenCalledWith(original.id, { name: 'Renamed', description: null });
      expect(store.projects()[0].name).toBe('Renamed');
      expect(store.selected()?.name).toBe('Renamed');
    });

    it('returns the ProblemDetails on 409 and leaves the list unchanged', async () => {
      const original = project();
      await seed([original]);
      service.update.mockReturnValue(httpError(409, { status: 409, detail: 'Archived.' }));

      const problem = await store.update(original.id, { name: 'Renamed', description: null });

      expect(problem?.status).toBe(409);
      expect(store.projects()).toEqual([original]);
    });
  });

  describe('archive', () => {
    it('removes the project from the list when archived ones are hidden', async () => {
      const p = project();
      await seed([p, project({ name: 'Mobile' })]);
      service.archive.mockReturnValue(of(undefined));

      const problem = await store.archive(p.id);

      expect(problem).toBeNull();
      expect(service.archive).toHaveBeenCalledWith(p.id);
      expect(store.projects().map((x) => x.id)).not.toContain(p.id);
      expect(store.totalCount()).toBe(1);
    });

    it('flags the project as archived when archived ones are shown', async () => {
      const p = project();
      service.list.mockReturnValue(of(pageOf([p])));
      await store.setIncludeArchived(true);
      service.archive.mockReturnValue(of(undefined));

      await store.archive(p.id);

      expect(store.projects()[0].isArchived).toBe(true);
      expect(store.totalCount()).toBe(1);
    });

    it('marks selected as archived', async () => {
      const p = project();
      service.get.mockReturnValue(of(p));
      await store.loadOne(p.id);
      service.archive.mockReturnValue(of(undefined));

      await store.archive(p.id);

      expect(store.selected()?.isArchived).toBe(true);
    });

    it('returns the ProblemDetails on 404 and leaves the list unchanged', async () => {
      const p = project();
      await seed([p]);
      service.archive.mockReturnValue(httpError(404, { status: 404, title: 'Project.NotFound' }));

      const problem = await store.archive(p.id);

      expect(problem?.status).toBe(404);
      expect(store.projects()).toEqual([p]);
    });
  });
});
