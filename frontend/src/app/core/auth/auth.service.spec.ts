import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';

import { AuthService } from './auth.service';
import { sessionExpiredInterceptor } from './session-expired.interceptor';

describe('AuthService', () => {
  let auth: AuthService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([sessionExpiredInterceptor])),
        provideHttpClientTesting(),
      ],
    });

    auth = TestBed.inject(AuthService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('starts loading and becomes authenticated with the user from /api/auth/me', async () => {
    expect(auth.status()).toBe('loading');

    const loading = auth.load();
    http.expectOne('/api/auth/me').flush({ name: 'Ana', provider: 'github' });
    await loading;

    expect(auth.status()).toBe('authenticated');
    expect(auth.user()).toEqual({ name: 'Ana', provider: 'github' });
  });

  it('is anonymous when /api/auth/me answers 401', async () => {
    const loading = auth.load();
    http.expectOne('/api/auth/me').flush(null, { status: 401, statusText: 'Unauthorized' });
    await loading;

    expect(auth.status()).toBe('anonymous');
    expect(auth.user()).toBeNull();
  });

  it('logout posts and clears the user', async () => {
    const loading = auth.load();
    http.expectOne('/api/auth/me').flush({ name: 'Ana', provider: 'google' });
    await loading;

    const leaving = auth.logout();
    const request = http.expectOne('/api/auth/logout');
    expect(request.request.method).toBe('POST');
    request.flush(null, { status: 204, statusText: 'No Content' });
    await leaving;

    expect(auth.isAuthenticated()).toBe(false);
  });

  it('any API 401 signs the user out', async () => {
    const loading = auth.load();
    http.expectOne('/api/auth/me').flush({ name: 'Ana', provider: 'google' });
    await loading;

    TestBed.inject(HttpClient)
      .get('/api/urls')
      .subscribe({ error: () => undefined });
    http.expectOne('/api/urls').flush(null, { status: 401, statusText: 'Unauthorized' });

    expect(auth.status()).toBe('anonymous');
  });

  it('builds a local login address that returns to the home page', () => {
    expect(auth.loginUrl('github')).toBe('/api/auth/login/github?returnUrl=%2F');
  });
});
