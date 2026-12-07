import { TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import { ProjectsService as ProjectsApi } from '../../../core/api/services';
import { ProjectsService } from './projects.service';

describe('ProjectsService', () => {
  let api: Record<
    'getProjects' | 'getProjectById' | 'createProject' | 'updateProject' | 'archiveProject',
    ReturnType<typeof vi.fn>
  >;
  let service: ProjectsService;

  beforeEach(() => {
    api = {
      getProjects: vi.fn(() => of()),
      getProjectById: vi.fn(() => of()),
      createProject: vi.fn(() => of()),
      updateProject: vi.fn(() => of()),
      archiveProject: vi.fn(() => of()),
    };
    TestBed.configureTestingModule({ providers: [{ provide: ProjectsApi, useValue: api }] });
    service = TestBed.inject(ProjectsService);
  });

  it('maps list params onto the generated PascalCase query params', () => {
    service.list({ page: 2, pageSize: 10, includeArchived: true });
    expect(api.getProjects).toHaveBeenCalledWith({ Page: 2, PageSize: 10, IncludeArchived: true });
  });

  it('passes the id to getProjectById', () => {
    service.get('id-1');
    expect(api.getProjectById).toHaveBeenCalledWith({ id: 'id-1' });
  });

  it('passes the body to createProject', () => {
    const body = { name: 'Website', description: null };
    service.create(body);
    expect(api.createProject).toHaveBeenCalledWith({ body });
  });

  it('passes id and body to updateProject', () => {
    const body = { name: 'Website', description: 'Docs' };
    service.update('id-1', body);
    expect(api.updateProject).toHaveBeenCalledWith({ id: 'id-1', body });
  });

  it('passes the id to archiveProject', () => {
    service.archive('id-1');
    expect(api.archiveProject).toHaveBeenCalledWith({ id: 'id-1' });
  });
});
