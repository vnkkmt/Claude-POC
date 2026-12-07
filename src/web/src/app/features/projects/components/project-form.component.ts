import { ChangeDetectionStrategy, Component, effect, inject, input, output, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { ProjectDto } from '../../../core/api/models';
import { applyProblemToForm, ProblemDetails } from '../../../core/errors/problem-details';
import { ProjectInput } from '../data/projects.service';

/** Create/edit form. Presentational: no store, no services (src/web/CLAUDE.md). */
@Component({
  selector: 'app-project-form',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [ReactiveFormsModule, MatFormFieldModule, MatInputModule, MatButtonModule],
  styles: `
    form { display: flex; flex-direction: column; gap: 0.5rem; max-width: 40rem; }
    .actions { display: flex; gap: 0.5rem; }
    .form-error { color: var(--mat-sys-error); }
  `,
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

      <div class="actions">
        <button mat-flat-button type="submit" [disabled]="saving()">Save</button>
        <button mat-button type="button" (click)="cancelled.emit()">Cancel</button>
      </div>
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
