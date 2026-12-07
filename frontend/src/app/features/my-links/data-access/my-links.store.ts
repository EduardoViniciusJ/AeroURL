import { HttpErrorResponse } from '@angular/common/http';
import { computed, inject, Injectable, signal } from '@angular/core';

import { apiErrorMessage } from '../../../core/api/api-error-message';
import { MyLink, toMyLink } from '../models/my-link.model';
import { MyLinksService } from './my-links.service';

// State of the "Meus links" list, kept in signals for this feature only (no global store).
@Injectable({ providedIn: 'root' })
export class MyLinksStore {
  private readonly service = inject(MyLinksService);

  private readonly links = signal<MyLink[]>([]);

  private readonly cursor = signal<string | null>(null);

  readonly items = this.links.asReadonly();

  readonly loading = signal(false);

  readonly loaded = signal(false);

  readonly error = signal<string | null>(null);

  readonly hasMore = computed(() => this.cursor() !== null);

  async loadFirstPage(): Promise<void> {
    this.links.set([]);
    this.cursor.set(null);
    this.loaded.set(false);
    await this.fetch(null);
  }

  async loadMore(): Promise<void> {
    if (this.loading() || !this.hasMore()) {
      return;
    }

    await this.fetch(this.cursor());
  }

  // A link created on this page goes to the top without asking the API again.
  prepend(link: MyLink): void {
    if (!this.loaded()) {
      return;
    }

    this.links.update((current) => [
      link,
      ...current.filter((item) => item.shortCode !== link.shortCode),
    ]);
  }

  // Returns an error message, or null when the link is gone (deleted now or already before).
  async delete(shortCode: string): Promise<string | null> {
    try {
      await this.service.delete(shortCode);
    } catch (error) {
      if (!(error instanceof HttpErrorResponse && error.status === 404)) {
        return apiErrorMessage(error);
      }
    }

    this.links.update((current) => current.filter((item) => item.shortCode !== shortCode));

    return null;
  }

  clear(): void {
    this.links.set([]);
    this.cursor.set(null);
    this.loaded.set(false);
    this.error.set(null);
  }

  private async fetch(after: string | null): Promise<void> {
    this.loading.set(true);
    this.error.set(null);

    try {
      const page = await this.service.list(after);
      const known = new Set(this.links().map((item) => item.shortCode));
      const fresh = page.items.map(toMyLink).filter((item) => !known.has(item.shortCode));

      this.links.update((current) => [...current, ...fresh]);
      this.cursor.set(page.nextCursor);
      this.loaded.set(true);
    } catch (error) {
      this.error.set(apiErrorMessage(error));
    } finally {
      this.loading.set(false);
    }
  }
}
