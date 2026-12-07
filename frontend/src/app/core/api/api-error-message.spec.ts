import { HttpErrorResponse, HttpHeaders } from '@angular/common/http';

import { apiErrorMessage } from './api-error-message';

function httpError(
  status: number,
  error: unknown = null,
  headers?: HttpHeaders,
): HttpErrorResponse {
  return new HttpErrorResponse({ status, error, headers });
}

describe('apiErrorMessage', () => {
  it('translates a known API detail', () => {
    const error = httpError(400, { detail: 'Only http and https addresses are accepted.' });

    expect(apiErrorMessage(error)).toBe('Só endereços http e https são aceitos.');
  });

  it('never shows an unknown server text', () => {
    const error = httpError(400, { detail: '<script>alert(1)</script>' });

    expect(apiErrorMessage(error)).toBe('Essa URL não é válida.');
  });

  it('uses Retry-After on 429', () => {
    const error = httpError(429, null, new HttpHeaders({ 'Retry-After': '30' }));

    expect(apiErrorMessage(error)).toContain('30 s');
  });

  it('rounds long waits to minutes', () => {
    const error = httpError(429, null, new HttpHeaders({ 'Retry-After': '125' }));

    expect(apiErrorMessage(error)).toContain('3 min');
  });

  it.each([500, 502, 503])('gives a generic message on %i', (status) => {
    expect(apiErrorMessage(httpError(status))).toContain('indisponível');
  });

  it('explains a lost connection', () => {
    expect(apiErrorMessage(httpError(0))).toContain('Sem conexão');
  });
});
