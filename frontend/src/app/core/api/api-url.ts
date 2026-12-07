// The API is on the same origin (Traefik in Docker, the ng serve proxy in development),
// so every call is a relative path and the session cookie goes along by itself.
export function isApiUrl(url: string): boolean {
  return url.startsWith('/api/');
}
