import { HttpInterceptorFn } from '@angular/common/http';

import { isApiUrl } from './api-url';

export const CSRF_HEADER_NAME = 'X-Requested-With';

export const CSRF_HEADER_VALUE = 'XMLHttpRequest';

const unsafeMethods = new Set(['POST', 'PUT', 'PATCH', 'DELETE']);

// The API refuses writes with a session that lack this header (T35).
// Only our own API gets it: a request to any other address goes out untouched.
export const apiCsrfInterceptor: HttpInterceptorFn = (request, next) => {
  if (!isApiUrl(request.url) || !unsafeMethods.has(request.method.toUpperCase())) {
    return next(request);
  }

  return next(request.clone({ setHeaders: { [CSRF_HEADER_NAME]: CSRF_HEADER_VALUE } }));
};
