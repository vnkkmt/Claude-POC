import { Injectable } from '@angular/core';
import { EMPTY, Observable } from 'rxjs';
import { CreateProjectRequest, PagedResultOfProjectDto, ProjectDto } from '../../../core/api/models';

/** Create and update share a body shape (spec §6). */
export type ProjectInput = CreateProjectRequest;

export interface ProjectListParams {
  page: number;
  pageSize: number;
  includeArchived: boolean;
}

// SHELL (stage 2, red): public API only, so the specs compile. Implemented next.
@Injectable({ providedIn: 'root' })
export class ProjectsService {
  list(_params: ProjectListParams): Observable<PagedResultOfProjectDto> {
    return EMPTY;
  }

  get(_id: string): Observable<ProjectDto> {
    return EMPTY;
  }

  create(_body: ProjectInput): Observable<ProjectDto> {
    return EMPTY;
  }

  update(_id: string, _body: ProjectInput): Observable<ProjectDto> {
    return EMPTY;
  }

  archive(_id: string): Observable<void> {
    return EMPTY;
  }
}
