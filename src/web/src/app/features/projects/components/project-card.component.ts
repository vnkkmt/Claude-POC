import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ProjectDto } from '../../../core/api/models';

/** One project in the list. Presentational: input only. */
@Component({
  selector: 'app-project-card',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterLink],
  styles: `
    :host { display: block; padding: 0.75rem 0; }
    .badge { margin-left: 0.5rem; font-size: 0.75rem; padding: 0 0.4rem; border-radius: 0.25rem; border: 1px solid currentColor; }
    p { margin: 0.25rem 0 0; }
  `,
  template: `
    <a [routerLink]="[project().id]">{{ project().name }}</a>
    @if (project().isArchived) {
      <span class="badge">Archived</span>
    }
    @if (project().description; as description) {
      <p>{{ description }}</p>
    }
  `,
})
export class ProjectCardComponent {
  readonly project = input.required<ProjectDto>();
}
