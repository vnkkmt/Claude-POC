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
      // The generated type allows number | string for integers.
      this.patch({ items: result.items, totalCount: Number(result.totalCount), loading: false });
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
    const id = ++this.requestId;
    this.patch({ loading: true, error: null, selected: null });
    try {
      const selected = await firstValueFrom(this.service.get(projectId));
      if (id !== this.requestId) return; // a newer load started; drop this one
      this.patch({ selected, loading: false });
    } catch (err) {
      if (id !== this.requestId) return;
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
      this.state.update((s) => ({
        ...s,
        items: s.items.map((p) => (p.id === updated.id ? updated : p)),
        selected: s.selected?.id === updated.id ? updated : s.selected,
      }));
    });
  }

  archive(projectId: string): Promise<ProblemDetails | null> {
    return this.mutate(async () => {
      await firstValueFrom(this.service.archive(projectId), { defaultValue: undefined }); // 204: no body
      this.state.update((s) => {
        const inList = s.items.some((p) => p.id === projectId);
        return {
          ...s,
          items: s.includeArchived
            ? s.items.map((p) => (p.id === projectId ? { ...p, isArchived: true } : p))
            : s.items.filter((p) => p.id !== projectId),
          totalCount: !s.includeArchived && inList ? s.totalCount - 1 : s.totalCount,
          selected: s.selected?.id === projectId ? { ...s.selected, isArchived: true } : s.selected,
        };
      });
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
    this.state.update((s) => ({ ...s, ...partial }));
  }
}
