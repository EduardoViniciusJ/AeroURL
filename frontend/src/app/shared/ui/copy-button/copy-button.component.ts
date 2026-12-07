import { ChangeDetectionStrategy, Component, input, OnDestroy, signal } from '@angular/core';

import { AppIconComponent } from '../app-icon/app-icon.component';

@Component({
  selector: 'app-copy-button',
  imports: [AppIconComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <button
      type="button"
      class="btn btn-sm"
      [class.btn-success]="copied()"
      [attr.aria-label]="copied() ? 'Copiado' : label()"
      (click)="copy()"
    >
      <app-icon name="copy" [size]="16" />
      <span class="hidden sm:inline">{{ copied() ? 'Copiado!' : 'Copiar' }}</span>
    </button>
  `,
})
export class CopyButtonComponent implements OnDestroy {
  readonly text = input.required<string>();

  readonly label = input('Copiar link');

  protected readonly copied = signal(false);

  private timer: ReturnType<typeof setTimeout> | undefined;

  async copy(): Promise<void> {
    try {
      await navigator.clipboard.writeText(this.text());
      this.copied.set(true);
      clearTimeout(this.timer);
      this.timer = setTimeout(() => this.copied.set(false), 2000);
    } catch {
      // Clipboard blocked by the browser: the link stays visible to copy by hand.
      this.copied.set(false);
    }
  }

  ngOnDestroy(): void {
    clearTimeout(this.timer);
  }
}
