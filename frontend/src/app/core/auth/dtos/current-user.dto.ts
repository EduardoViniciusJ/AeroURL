// Answer of GET /api/auth/me: the name and the provider, never the internal id.
export interface CurrentUserDto {
  name: string;
  provider: string;
}
