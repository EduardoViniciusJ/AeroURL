import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';

import { apiCsrfInterceptor, CSRF_HEADER_NAME, CSRF_HEADER_VALUE } from './api-csrf.interceptor';

describe('apiCsrfInterceptor', () => {
  let http: HttpClient;
  let controller: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([apiCsrfInterceptor])),
        provideHttpClientTesting(),
      ],
    });

    http = TestBed.inject(HttpClient);
    controller = TestBed.inject(HttpTestingController);
  });

  afterEach(() => controller.verify());

  it.each(['POST', 'PUT', 'PATCH', 'DELETE'])('adds the header to %s on the API', (method) => {
    http.request(method, '/api/urls/abc123').subscribe();

    const request = controller.expectOne('/api/urls/abc123');
    expect(request.request.headers.get(CSRF_HEADER_NAME)).toBe(CSRF_HEADER_VALUE);
    request.flush(null);
  });

  it('does not add the header to reads', () => {
    http.get('/api/urls').subscribe();

    const request = controller.expectOne('/api/urls');
    expect(request.request.headers.has(CSRF_HEADER_NAME)).toBe(false);
    request.flush({});
  });

  it('does not add the header outside the API', () => {
    http.post('https://example.com/api/anything', {}).subscribe();
    http.post('/apiary', {}).subscribe();

    for (const url of ['https://example.com/api/anything', '/apiary']) {
      const request = controller.expectOne(url);
      expect(request.request.headers.has(CSRF_HEADER_NAME)).toBe(false);
      request.flush(null);
    }
  });
});
