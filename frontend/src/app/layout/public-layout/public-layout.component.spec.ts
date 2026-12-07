import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';

import { PublicLayoutComponent } from './public-layout.component';

describe('PublicLayoutComponent', () => {
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [PublicLayoutComponent],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    });

    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  async function render(me: {
    status: number;
    body: { name: string; provider: string } | null;
  }): Promise<HTMLElement> {
    const fixture = TestBed.createComponent(PublicLayoutComponent);
    http
      .expectOne('/api/auth/me')
      .flush(me.body, { status: me.status, statusText: me.status === 200 ? 'OK' : 'Unauthorized' });
    await fixture.whenStable();

    return fixture.nativeElement as HTMLElement;
  }

  it('offers Google and GitHub login to an anonymous visitor', async () => {
    const element = await render({ status: 401, body: null });
    const links = Array.from(element.querySelectorAll('a[role="menuitem"]')).map((link) =>
      link.getAttribute('href'),
    );

    expect(links).toEqual([
      '/api/auth/login/google?returnUrl=%2F',
      '/api/auth/login/github?returnUrl=%2F',
    ]);
  });

  it('shows the name and the logout button when signed in', async () => {
    const element = await render({ status: 200, body: { name: 'Bruno', provider: 'google' } });

    expect(element.textContent).toContain('Bruno');
    expect(element.textContent).toContain('Sair');
    expect(element.querySelector('a[role="menuitem"]')).toBeNull();
  });

  it('renders a hostile name as text', async () => {
    const element = await render({
      status: 200,
      body: { name: '<img src=x onerror=alert(1)>', provider: 'github' },
    });

    expect(element.querySelector('img')).toBeNull();
    expect(element.textContent).toContain('<img src=x onerror=alert(1)>');
  });
});
