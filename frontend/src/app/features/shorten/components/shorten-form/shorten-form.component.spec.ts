import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';

import { ShortLink } from '../../models/short-link.model';
import { ShortenFormComponent } from './shorten-form.component';

describe('ShortenFormComponent', () => {
  let fixture: ComponentFixture<ShortenFormComponent>;
  let http: HttpTestingController;
  let element: HTMLElement;

  beforeEach(async () => {
    TestBed.configureTestingModule({
      imports: [ShortenFormComponent],
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });

    fixture = TestBed.createComponent(ShortenFormComponent);
    http = TestBed.inject(HttpTestingController);
    element = fixture.nativeElement as HTMLElement;
    await fixture.whenStable();
  });

  afterEach(() => http.verify());

  function type(value: string): void {
    const input = element.querySelector('input') as HTMLInputElement;
    input.value = value;
    input.dispatchEvent(new Event('input'));
  }

  function submit(): void {
    element.querySelector('form')!.dispatchEvent(new Event('submit'));
  }

  it('shortens, shows the link and tells the page', async () => {
    const emitted: ShortLink[] = [];
    fixture.componentInstance.shortened.subscribe((link) => emitted.push(link));

    type('example.com/long');
    submit();

    const request = http.expectOne('/api/shorten');
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual({ url: 'https://example.com/long' });
    request.flush({
      shortCode: 'k3G7Qa',
      shortUrl: 'https://aero.test/k3G7Qa',
      originalUrl: 'https://example.com/long',
      createdAt: '2026-12-06T12:00:00Z',
    });
    await fixture.whenStable();

    expect(element.textContent).toContain('https://aero.test/k3G7Qa');
    expect(emitted.map((link) => link.shortCode)).toEqual(['k3G7Qa']);
    expect((element.querySelector('input') as HTMLInputElement).value).toBe('');
  });

  it('does not call the API with an empty field', async () => {
    type('   ');
    submit();
    await fixture.whenStable();

    http.expectNone('/api/shorten');
    expect(element.querySelector('[role="alert"]')?.textContent).toContain('Cole uma URL');
  });

  it('shows the rate limit message', async () => {
    type('https://example.com');
    submit();

    http.expectOne('/api/shorten').flush(null, {
      status: 429,
      statusText: 'Too Many Requests',
      headers: { 'Retry-After': '20' },
    });
    await fixture.whenStable();

    expect(element.querySelector('[role="alert"]')?.textContent).toContain('20 s');
  });

  it('renders the original URL as text, never as HTML', async () => {
    type('https://example.com/<img src=x onerror=alert(1)>');
    submit();

    http.expectOne('/api/shorten').flush({
      shortCode: 'abc123',
      shortUrl: 'https://aero.test/abc123',
      originalUrl: 'https://example.com/<img src=x onerror=alert(1)>',
      createdAt: '2026-12-06T12:00:00Z',
    });
    await fixture.whenStable();

    expect(element.querySelector('img')).toBeNull();
    expect(element.textContent).toContain('<img src=x onerror=alert(1)>');
  });
});
