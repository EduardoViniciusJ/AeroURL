import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { computed, inject, Injectable, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';

import { CurrentUserDto } from './dtos/current-user.dto';
import { CurrentUser, LoginProvider } from './models/current-user.model';

export type AuthStatus = 'loading' | 'anonymous' | 'authenticated';

// The session lives in an HttpOnly cookie: JavaScript never sees it.
// This service only asks the API who is signed in and keeps the answer in signals.
@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);

  private readonly currentUser = signal<CurrentUser | null>(null);

  private readonly currentStatus = signal<AuthStatus>('loading');

  readonly user = this.currentUser.asReadonly();

  readonly status = this.currentStatus.asReadonly();

  readonly isAuthenticated = computed(() => this.currentStatus() === 'authenticated');

  async load(): Promise<void> {
    try {
      const dto = await firstValueFrom(this.http.get<CurrentUserDto>('/api/auth/me'));
      this.currentUser.set({ name: dto.name, provider: toProvider(dto.provider) });
      this.currentStatus.set('authenticated');
    } catch (error) {
      // 401 is the normal "not signed in"; any other failure also leaves the page usable without login.
      if (!(error instanceof HttpErrorResponse)) {
        throw error;
      }

      this.markSignedOut();
    }
  }

  async logout(): Promise<void> {
    await firstValueFrom(this.http.post('/api/auth/logout', null));
    this.markSignedOut();
  }

  // Called when any request answers 401: the session ended on the server.
  markSignedOut(): void {
    this.currentUser.set(null);
    this.currentStatus.set('anonymous');
  }

  // A full page navigation, not an API call: the browser goes to Google/GitHub and comes back to "/".
  loginUrl(provider: LoginProvider): string {
    return `/api/auth/login/${provider}?returnUrl=${encodeURIComponent('/')}`;
  }
}

function toProvider(value: string): LoginProvider | null {
  return value === 'google' || value === 'github' ? value : null;
}
