import { Routes } from '@angular/router';

// Every feature is lazy loaded (src/web/CLAUDE.md).
export const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'projects' },
  { path: 'projects', loadChildren: () => import('./features/projects/projects.routes') },
];
