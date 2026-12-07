import { ChangeDetectionStrategy, Component, inject, output, signal } from '@angular/core';
import { FormControl, ReactiveFormsModule } from '@angular/forms';

import { apiErrorMessage } from '../../../../core/api/api-error-message';
import { AppIconComponent } from '../../../../shared/ui/app-icon/app-icon.component';
import { CopyButtonComponent } from '../../../../shared/ui/copy-button/copy-button.component';
import { ShortenService } from '../../data-access/shorten.service';
import { ShortLink } from '../../models/short-link.model';
import { MAX_URL_LENGTH, prepareUrl } from '../../models/url-input';

@Component({
  selector: 'app-shorten-form',
  imports: [ReactiveFormsModule, AppIconComponent, CopyButtonComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './shorten-form.component.html',
})
export class ShortenFormComponent {
  // The page uses it to put the new link at the top of "Meus links".
  readonly shortened = output<ShortLink>();

  protected readonly maxLength = MAX_URL_LENGTH;

  protected readonly url = new FormControl('', { nonNullable: true });

  protected readonly loading = signal(false);

  protected readonly error = signal<string | null>(null);

  protected readonly result = signal<ShortLink | null>(null);

  private readonly shortenService = inject(ShortenService);

  async submit(): Promise<void> {
    if (this.loading()) {
      return;
    }

    const prepared = prepareUrl(this.url.value);

    if (!prepared.ok) {
      this.error.set(prepared.message);
      return;
    }

    this.loading.set(true);
    this.error.set(null);

    try {
      const link = await this.shortenService.shorten(prepared.url);
      this.result.set(link);
      this.url.setValue('');
      this.shortened.emit(link);
    } catch (error) {
      this.error.set(apiErrorMessage(error));
    } finally {
      this.loading.set(false);
    }
  }
}
