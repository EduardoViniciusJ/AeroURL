import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { firstValueFrom } from 'rxjs';

import { MyLinksPageDto } from '../dtos/my-links.dto';

export const PAGE_SIZE = 20;

@Injectable({ providedIn: 'root' })
export class MyLinksService {
  private readonly http = inject(HttpClient);

  // after: the cursor of the previous page (the last short code shown); null for the first page.
  list(after: string | null): Promise<MyLinksPageDto> {
    let params = new HttpParams().set('limit', PAGE_SIZE);

    if (after) {
      params = params.set('after', after);
    }

    return firstValueFrom(this.http.get<MyLinksPageDto>('/api/urls', { params }));
  }

  async delete(shortCode: string): Promise<void> {
    await firstValueFrom(this.http.delete<void>(`/api/urls/${encodeURIComponent(shortCode)}`));
  }
}
