// Same limit as the API (UrlRules.MaxLength): the browser refuses before sending.
export const MAX_URL_LENGTH = 4096;

export type UrlInputResult = { ok: true; url: string } | { ok: false; message: string };

// People paste "example.com/page" without the scheme: https is the safe guess.
// Everything else (private addresses, own domain, credentials) is checked by the API.
export function prepareUrl(raw: string): UrlInputResult {
  const value = raw.trim();

  if (!value) {
    return { ok: false, message: 'Cole uma URL para encurtar.' };
  }

  const url = /^[a-z][a-z0-9+.-]*:\/\//i.test(value) ? value : `https://${value}`;

  if (url.length > MAX_URL_LENGTH) {
    return { ok: false, message: `A URL pode ter no máximo ${MAX_URL_LENGTH} caracteres.` };
  }

  return { ok: true, url };
}
