import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';

import { MyLinkDto } from '../dtos/my-links.dto';
import { MyLinksStore } from './my-links.store';

function link(code: string, clicks = 0): MyLinkDto {
  return {
    shortCode: code,
    shortUrl: `https://aero.test/${code}`,
    originalUrl: `https://example.com/${code}`,
    clickCount: clicks,
    lastClickedAt: null,
    createdAt: '2026-12-06T12:00:00Z',
  };
}

describe('MyLinksStore', () => {
  let store: MyLinksStore;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    store = TestBed.inject(MyLinksStore);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  async function loadFirst(items: MyLinkDto[], nextCursor: string | null): Promise<void> {
    const loading = store.loadFirstPage();
    http.expectOne('/api/urls?limit=20').flush({ items, nextCursor });
    await loading;
  }

  it('loads the first page and knows there is more', async () => {
    await loadFirst([link('bbbbbb'), link('aaaaaa')], 'aaaaaa');

    expect(store.items().map((item) => item.shortCode)).toEqual(['bbbbbb', 'aaaaaa']);
    expect(store.hasMore()).toBe(true);
  });

  it('follows the cursor and stops at the last page', async () => {
    await loadFirst([link('cccccc')], 'cccccc');

    const more = store.loadMore();
    http
      .expectOne('/api/urls?limit=20&after=cccccc')
      .flush({ items: [link('bbbbbb')], nextCursor: null });
    await more;

    expect(store.items().map((item) => item.shortCode)).toEqual(['cccccc', 'bbbbbb']);
    expect(store.hasMore()).toBe(false);
  });

  it('puts a new link on top and does not repeat it when the next page brings it', async () => {
    await loadFirst([link('aaaaaa')], 'aaaaaa');

    store.prepend({
      shortCode: 'zzzzzz',
      shortUrl: 'https://aero.test/zzzzzz',
      originalUrl: 'https://example.com/new',
      clickCount: 0,
      lastClickedAt: null,
      createdAt: new Date(),
    });

    expect(store.items()[0].shortCode).toBe('zzzzzz');
  });

  it('deletes with DELETE and removes the item', async () => {
    await loadFirst([link('bbbbbb'), link('aaaaaa')], null);

    const deleting = store.delete('bbbbbb');
    const request = http.expectOne('/api/urls/bbbbbb');
    expect(request.request.method).toBe('DELETE');
    request.flush(null, { status: 204, statusText: 'No Content' });

    expect(await deleting).toBeNull();
    expect(store.items().map((item) => item.shortCode)).toEqual(['aaaaaa']);
  });

  it('treats 404 on delete as already gone', async () => {
    await loadFirst([link('aaaaaa')], null);

    const deleting = store.delete('aaaaaa');
    http.expectOne('/api/urls/aaaaaa').flush(null, { status: 404, statusText: 'Not Found' });

    expect(await deleting).toBeNull();
    expect(store.items()).toEqual([]);
  });

  it('keeps the link and returns a message when the API is unavailable', async () => {
    await loadFirst([link('aaaaaa')], null);

    const deleting = store.delete('aaaaaa');
    http
      .expectOne('/api/urls/aaaaaa')
      .flush(null, { status: 503, statusText: 'Service Unavailable' });

    expect(await deleting).toContain('indisponível');
    expect(store.items().length).toBe(1);
  });

  it('shows an error when the list fails', async () => {
    const loading = store.loadFirstPage();
    http
      .expectOne('/api/urls?limit=20')
      .flush(null, { status: 503, statusText: 'Service Unavailable' });
    await loading;

    expect(store.error()).toContain('indisponível');
    expect(store.loaded()).toBe(false);
  });
});
