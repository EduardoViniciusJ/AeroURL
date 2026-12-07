import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { tap } from 'rxjs';

import { isApiUrl } from '../api/api-url';
import { AuthService } from './auth.service';

// Any API call answering 401 means the session ended (expired or signed out in another tab):
// the header switches back to "Entrar" without waiting for a reload.
export const sessionExpiredInterceptor: HttpInterceptorFn = (request, next) => {
  if (!isApiUrl(request.url)) {
    return next(request);
  }

  const auth = inject(AuthService);

  return next(request).pipe(
    tap({
      error: (error: unknown) => {
        if (error instanceof HttpErrorResponse && error.status === 401) {
          auth.markSignedOut();
        }
      },
    }),
  );
};
