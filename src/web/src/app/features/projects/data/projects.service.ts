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

  list({ page, pageSize, includeArchived }: ProjectListParams): Observable<PagedResultOfProjectDto> {
    // The generated GetProjects$Params uses PascalCase names (from the API's [AsParameters] record).
    return this.api.getProjects({ Page: page, PageSize: pageSize, IncludeArchived: includeArchived });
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
