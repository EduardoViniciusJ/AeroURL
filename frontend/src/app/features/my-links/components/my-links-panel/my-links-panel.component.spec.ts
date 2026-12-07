import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';

import { MyLinksPanelComponent } from './my-links-panel.component';

describe('MyLinksPanelComponent', () => {
  let fixture: ComponentFixture<MyLinksPanelComponent>;
  let http: HttpTestingController;
  let element: HTMLElement;

  beforeEach(() => {
    // jsdom has no <dialog> methods.
    HTMLDialogElement.prototype.showModal ??= function (this: HTMLDialogElement) {
      this.open = true;
    };
    HTMLDialogElement.prototype.close ??= function (this: HTMLDialogElement) {
      this.open = false;
      this.dispatchEvent(new Event('close'));
    };

    TestBed.configureTestingModule({
      imports: [MyLinksPanelComponent],
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });

    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(MyLinksPanelComponent);
    element = fixture.nativeElement as HTMLElement;
  });

  afterEach(() => http.verify());

  // The store awaits the HTTP answer in plain promises: let them finish, then render.
  async function settle(): Promise<void> {
    await new Promise((resolve) => setTimeout(resolve));
    await fixture.whenStable();
  }

  async function load(items: unknown[], nextCursor: string | null = null): Promise<void> {
    fixture.detectChanges();
    http.expectOne('/api/urls?limit=20').flush({ items, nextCursor });
    await settle();
  }

  it('shows an empty state', async () => {
    await load([]);

    expect(element.textContent).toContain('Você ainda não tem links');
  });

  it('shows clicks, last click and the original URL as text', async () => {
    await load([
      {
        shortCode: 'abc123',
        shortUrl: 'https://aero.test/abc123',
        originalUrl: 'https://example.com/<b>bold</b>',
        clickCount: 12,
        lastClickedAt: '2026-12-06T10:30:00Z',
        createdAt: '2026-12-01T09:00:00Z',
      },
    ]);

    expect(element.textContent).toContain('12 cliques');
    expect(element.textContent).toContain('último em');
    expect(element.querySelector('b')).toBeNull();
    expect(element.textContent).toContain('https://example.com/<b>bold</b>');
    expect(element.querySelector('a[href="https://aero.test/abc123"]')?.getAttribute('rel')).toBe(
      'noopener noreferrer',
    );
  });

  it('asks before deleting and deletes on confirm', async () => {
    await load([
      {
        shortCode: 'abc123',
        shortUrl: 'https://aero.test/abc123',
        originalUrl: 'https://example.com/a',
        clickCount: 0,
        lastClickedAt: null,
        createdAt: '2026-12-01T09:00:00Z',
      },
    ]);

    (element.querySelector('button[aria-label^="Excluir"]') as HTMLButtonElement).click();
    await fixture.whenStable();
    http.expectNone('/api/urls/abc123');
    expect(element.querySelector('dialog')?.open).toBe(true);

    (element.querySelector('dialog .btn-error') as HTMLButtonElement).click();
    http.expectOne('/api/urls/abc123').flush(null, { status: 204, statusText: 'No Content' });
    await settle();

    expect(element.textContent).toContain('Você ainda não tem links');
    expect(element.querySelector('dialog')?.open).toBe(false);
  });
});
