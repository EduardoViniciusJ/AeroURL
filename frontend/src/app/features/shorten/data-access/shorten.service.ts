import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { firstValueFrom } from 'rxjs';

import { ShortenUrlRequestDto, ShortenUrlResponseDto } from '../dtos/shorten-url.dto';
import { ShortLink, toShortLink } from '../models/short-link.model';

@Injectable({ providedIn: 'root' })
export class ShortenService {
  private readonly http = inject(HttpClient);

  async shorten(url: string): Promise<ShortLink> {
    const body: ShortenUrlRequestDto = { url };
    const dto = await firstValueFrom(this.http.post<ShortenUrlResponseDto>('/api/shorten', body));

    return toShortLink(dto);
  }
}
