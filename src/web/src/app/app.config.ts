import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { ApplicationConfig, provideBrowserGlobalErrorListeners } from '@angular/core';
import { provideRouter, withComponentInputBinding } from '@angular/router';

import { environment } from '../environments/environment';
import { routes } from './app.routes';
import { provideApiConfiguration } from './core/api/api-configuration';

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    // withComponentInputBinding: route params bind to component input()s.
    provideRouter(routes, withComponentInputBinding()),
    // Functional interceptors from core/interceptors/ are registered here.
    provideHttpClient(withInterceptors([])),
    // Overrides the server URL baked into the generated client. '' keeps calls
    // same-origin, so in dev they go through proxy.conf.json.
    provideApiConfiguration(environment.apiBaseUrl),
  ],
};
