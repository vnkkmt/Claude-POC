import {
  ChangeDetectionStrategy,
  Component,
  effect,
  inject,
  input,
  signal,
  untracked,
} from '@angular/core';
import { DatePipe } from '@angular/common';
import { MatButtonModule } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatSnackBar } from '@angular/material/snack-bar';
import { RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { ProblemDetails, problemMessage } from '../../../core/errors/problem-details';
import {
  ConfirmDialogComponent,
  ConfirmDialogData,
} from '../../../shared/ui/confirm-dialog.component';
import { ProjectFormComponent } from '../components/project-form.component';
import { ProjectInput } from '../data/projects.service';
import { ProjectsStore } from '../data/projects.store';

@Component({
  selector: 'app-project-detail-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [DatePipe, MatButtonModule, MatProgressSpinnerModule, RouterLink, ProjectFormComponent],
  styles: `
    :host { display: block; padding: 1rem; }
    .actions { display: flex; gap: 0.5rem; margin: 1rem 0; }
    .badge { margin-left: 0.5rem; font-size: 0.75rem; padding: 0 0.4rem; border-radius: 0.25rem; border: 1px solid currentColor; }
  `,
  template: `
    <a routerLink="..">&larr; Back to projects</a>

    @if (store.loading()) {
      <mat-progress-spinner mode="indeterminate" diameter="40" aria-label="Loading project" />
    } @else if (store.error(); as error) {
      <div role="alert">
        <p>{{ problemMessage(error) }}</p>
        <button mat-stroked-button type="button" (click)="retry()">Retry</button>
      </div>
    } @else if (store.selected(); as project) {
      <h1>
        {{ project.name }}
        @if (project.isArchived) {
          <span class="badge">Archived</span>
        }
      </h1>

      @if (editing()) {
        <section aria-label="Edit project">
          <app-project-form
            [project]="project"
            [problem]="editProblem()"
            [saving]="store.saving()"
            (save)="update($event)"
            (cancelled)="editing.set(false)"
          />
        </section>
      } @else {
        <p>{{ project.description ?? 'No description.' }}</p>
        <p>
          Created {{ project.createdAt | date: 'medium' }} · Updated
          {{ project.updatedAt | date: 'medium' }}
        </p>
        @if (!project.isArchived) {
          <div class="actions">
            <button mat-flat-button type="button" (click)="startEdit()">Edit</button>
            <button mat-stroked-button type="button" [disabled]="store.saving()" (click)="archive()">
              Archive
            </button>
          </div>
        }
      }
    }
  `,
})
export class ProjectDetailPage {
  readonly id = input.required<string>(); // bound from :id by withComponentInputBinding()

  protected readonly store = inject(ProjectsStore);
  private readonly dialog = inject(MatDialog);
  private readonly snackBar = inject(MatSnackBar);

  protected readonly editing = signal(false);
  protected readonly editProblem = signal<ProblemDetails | null>(null);
  protected readonly problemMessage = problemMessage;

  constructor() {
    effect(() => {
      const id = this.id(); // the only dependency
      untracked(() => {
        this.editing.set(false);
        void this.store.loadOne(id); // store signal reads don't re-trigger
      });
    });
  }

  protected retry(): void {
    void this.store.loadOne(this.id());
  }

  protected startEdit(): void {
    this.editProblem.set(null);
    this.editing.set(true);
  }

  protected async update(input: ProjectInput): Promise<void> {
    const problem = await this.store.update(this.id(), input);
    this.editProblem.set(problem);
    if (!problem) {
      this.editing.set(false);
      this.snackBar.open('Project updated', undefined, { duration: 3000 });
    }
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
    this.snackBar.open(problem ? problemMessage(problem) : 'Project archived', undefined, {
      duration: 3000,
    });
  }
}
