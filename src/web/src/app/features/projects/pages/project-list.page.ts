import { ChangeDetectionStrategy, Component, inject, OnInit, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatPaginatorModule } from '@angular/material/paginator';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatSlideToggleModule } from '@angular/material/slide-toggle';
import { MatSnackBar } from '@angular/material/snack-bar';
import { ProblemDetails, problemMessage } from '../../../core/errors/problem-details';
import { ProjectCardComponent } from '../components/project-card.component';
import { ProjectFormComponent } from '../components/project-form.component';
import { ProjectInput } from '../data/projects.service';
import { ProjectsStore } from '../data/projects.store';

@Component({
  selector: 'app-project-list-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    MatButtonModule,
    MatPaginatorModule,
    MatProgressSpinnerModule,
    MatSlideToggleModule,
    ProjectCardComponent,
    ProjectFormComponent,
  ],
  styles: `
    :host { display: block; padding: 1rem; }
    header { display: flex; align-items: center; gap: 1rem; flex-wrap: wrap; }
    h1 { margin-right: auto; }
    ul { list-style: none; padding: 0; }
  `,
  template: `
    <header>
      <h1>Projects</h1>
      <mat-slide-toggle
        [checked]="store.includeArchived()"
        (change)="store.setIncludeArchived($event.checked)"
        >Show archived</mat-slide-toggle
      >
      <button mat-flat-button type="button" (click)="openCreate()">New project</button>
    </header>

    @if (creating()) {
      <section aria-label="New project">
        <app-project-form
          [problem]="createProblem()"
          [saving]="store.saving()"
          (save)="create($event)"
          (cancelled)="creating.set(false)"
        />
      </section>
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
        aria-label="Select page of projects"
      />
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
