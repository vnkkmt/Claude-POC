import { Routes } from '@angular/router';
import { ProjectsStore } from './data/projects.store';

export default [
  {
    path: '',
    providers: [ProjectsStore], // one store instance per visit to the feature
    children: [
      {
        path: '',
        title: 'Projects',
        loadComponent: () => import('./pages/project-list.page').then((m) => m.ProjectListPage),
      },
      {
        path: ':id',
        title: 'Project',
        loadComponent: () =>
          import('./pages/project-detail.page').then((m) => m.ProjectDetailPage),
      },
    ],
  },
] satisfies Routes;
