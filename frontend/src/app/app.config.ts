import { provideHttpClient, withFetch, withInterceptors } from '@angular/common/http';
import { ApplicationConfig, provideBrowserGlobalErrorListeners } from '@angular/core';
import { provideRouter } from '@angular/router';

import { apiCsrfInterceptor } from './core/api/api-csrf.interceptor';
import { sessionExpiredInterceptor } from './core/auth/session-expired.interceptor';
import { routes } from './app.routes';

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideHttpClient(
      withFetch(),
      withInterceptors([apiCsrfInterceptor, sessionExpiredInterceptor]),
    ),
    provideRouter(routes),
  ],
};
