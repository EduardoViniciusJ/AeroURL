import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { RouterLink, RouterOutlet } from '@angular/router';

import { AuthService } from '../../core/auth/auth.service';
import { LOGIN_PROVIDERS } from '../../core/auth/models/current-user.model';
import { AppIconComponent } from '../../shared/ui/app-icon/app-icon.component';

@Component({
  selector: 'app-public-layout',
  imports: [RouterLink, RouterOutlet, AppIconComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './public-layout.component.html',
})
export class PublicLayoutComponent {
  protected readonly auth = inject(AuthService);

  protected readonly providers = LOGIN_PROVIDERS;

  protected readonly loggingOut = signal(false);

  constructor() {
    void this.auth.load();
  }

  async logout(): Promise<void> {
    this.loggingOut.set(true);

    try {
      await this.auth.logout();
    } catch {
      // The session may already be gone; reloading "who am I" shows the real state.
      await this.auth.load();
    } finally {
      this.loggingOut.set(false);
    }
  }
}
