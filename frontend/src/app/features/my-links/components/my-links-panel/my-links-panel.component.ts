import {
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  inject,
  OnInit,
  signal,
  viewChild,
} from '@angular/core';

import { formatClicks, formatDateTime } from '../../../../shared/format/date';
import { AppIconComponent } from '../../../../shared/ui/app-icon/app-icon.component';
import { CopyButtonComponent } from '../../../../shared/ui/copy-button/copy-button.component';
import { MyLinksStore } from '../../data-access/my-links.store';
import { MyLink } from '../../models/my-link.model';

@Component({
  selector: 'app-my-links-panel',
  imports: [AppIconComponent, CopyButtonComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './my-links-panel.component.html',
})
export class MyLinksPanelComponent implements OnInit {
  protected readonly store = inject(MyLinksStore);

  protected readonly formatClicks = formatClicks;

  protected readonly formatDateTime = formatDateTime;

  // The link waiting for "Excluir" in the confirmation dialog.
  protected readonly pendingDelete = signal<MyLink | null>(null);

  protected readonly deleting = signal(false);

  protected readonly deleteError = signal<string | null>(null);

  private readonly dialog = viewChild.required<ElementRef<HTMLDialogElement>>('confirmDialog');

  ngOnInit(): void {
    void this.store.loadFirstPage();
  }

  askDelete(link: MyLink): void {
    this.pendingDelete.set(link);
    this.deleteError.set(null);
    this.dialog().nativeElement.showModal();
  }

  closeDialog(): void {
    this.dialog().nativeElement.close();
  }

  // The dialog's own "close" event (Esc, button or backdrop) resets the state.
  onDialogClosed(): void {
    this.pendingDelete.set(null);
    this.deleteError.set(null);
  }

  async confirmDelete(): Promise<void> {
    const link = this.pendingDelete();

    if (!link || this.deleting()) {
      return;
    }

    this.deleting.set(true);
    const error = await this.store.delete(link.shortCode);
    this.deleting.set(false);

    if (error) {
      this.deleteError.set(error);
      return;
    }

    this.closeDialog();
  }
}
