import { MAX_URL_LENGTH, prepareUrl } from './url-input';

describe('prepareUrl', () => {
  it('keeps a complete address', () => {
    expect(prepareUrl('  https://example.com/page  ')).toEqual({
      ok: true,
      url: 'https://example.com/page',
    });
  });

  it('adds https to an address without a scheme', () => {
    expect(prepareUrl('example.com/page')).toEqual({ ok: true, url: 'https://example.com/page' });
  });

  it('keeps another scheme, so the API can refuse it with its own message', () => {
    expect(prepareUrl('ftp://example.com')).toEqual({ ok: true, url: 'ftp://example.com' });
  });

  it('refuses an empty value', () => {
    expect(prepareUrl('   ').ok).toBe(false);
  });

  it('refuses a value over the API limit', () => {
    expect(prepareUrl('https://example.com/' + 'a'.repeat(MAX_URL_LENGTH)).ok).toBe(false);
  });
});
