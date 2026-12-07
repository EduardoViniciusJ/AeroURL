import { ChangeDetectionStrategy, Component, effect, inject, signal } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';

import { AuthService } from '../../../../core/auth/auth.service';
import { LOGIN_PROVIDERS } from '../../../../core/auth/models/current-user.model';
import { AppIconComponent } from '../../../../shared/ui/app-icon/app-icon.component';
import { MyLinksPanelComponent } from '../../../my-links/components/my-links-panel/my-links-panel.component';
import { MyLinksStore } from '../../../my-links/data-access/my-links.store';
import { fromShortLink } from '../../../my-links/models/my-link.model';
import { ShortenFormComponent } from '../../components/shorten-form/shorten-form.component';
import { ShortLink } from '../../models/short-link.model';

@Component({
  selector: 'app-home-page',
  imports: [ShortenFormComponent, MyLinksPanelComponent, AppIconComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './home-page.component.html',
})
export class HomePageComponent {
  protected readonly auth = inject(AuthService);

  protected readonly providers = LOGIN_PROVIDERS;

  // The API sends the browser to "/?login=failed" when Google/GitHub did not finish the login.
  protected readonly loginFailed = signal(false);

  private readonly myLinks = inject(MyLinksStore);

  private readonly router = inject(Router);

  constructor() {
    const route = inject(ActivatedRoute);

    if (route.snapshot.queryParamMap.get('login') === 'failed') {
      this.loginFailed.set(true);
      // Removes the flag from the address, so a reload does not show the message again.
      void this.router.navigate([], { queryParams: {}, replaceUrl: true });
    }

    // Signed out (button or expired session): the previous person's links leave the screen.
    effect(() => {
      if (this.auth.status() === 'anonymous') {
        this.myLinks.clear();
      }
    });
  }

  onShortened(link: ShortLink): void {
    if (this.auth.isAuthenticated()) {
      this.myLinks.prepend(fromShortLink(link));
    }
  }
}
