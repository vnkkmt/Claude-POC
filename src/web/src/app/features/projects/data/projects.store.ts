import { computed, Injectable } from '@angular/core';
import { ProjectDto } from '../../../core/api/models';
import { ProblemDetails } from '../../../core/errors/problem-details';
import { ProjectInput } from './projects.service';

// SHELL (stage 2, red): public API only, so the specs compile. Implemented next.
@Injectable()
export class ProjectsStore {
  readonly projects = computed<ProjectDto[]>(() => []);
  readonly page = computed(() => 1);
  readonly pageSize = computed(() => 20);
  readonly totalCount = computed(() => 0);
  readonly includeArchived = computed(() => false);
  readonly selected = computed<ProjectDto | null>(() => null);
  readonly loading = computed(() => false);
  readonly saving = computed(() => false);
  readonly error = computed<ProblemDetails | null>(() => null);
  readonly isEmpty = computed(() => false);

  async load(_page?: number): Promise<void> {}

  async setIncludeArchived(_includeArchived: boolean): Promise<void> {}

  async loadOne(_projectId: string): Promise<void> {}

  async create(_input: ProjectInput): Promise<ProblemDetails | null> {
    return null;
  }

  async update(_projectId: string, _input: ProjectInput): Promise<ProblemDetails | null> {
    return null;
  }

  async archive(_projectId: string): Promise<ProblemDetails | null> {
    return null;
  }
}
