export type LoginProvider = 'google' | 'github';

export interface CurrentUser {
  name: string;
  provider: LoginProvider | null;
}

export const LOGIN_PROVIDERS: readonly { id: LoginProvider; label: string }[] = [
  { id: 'google', label: 'Google' },
  { id: 'github', label: 'GitHub' },
];
