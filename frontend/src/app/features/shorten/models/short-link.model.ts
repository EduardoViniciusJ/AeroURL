import { ShortenUrlResponseDto } from '../dtos/shorten-url.dto';

export interface ShortLink {
  shortCode: string;
  shortUrl: string;
  originalUrl: string;
  createdAt: Date;
}

export function toShortLink(dto: ShortenUrlResponseDto): ShortLink {
  return {
    shortCode: dto.shortCode,
    shortUrl: dto.shortUrl,
    originalUrl: dto.originalUrl,
    createdAt: new Date(dto.createdAt),
  };
}
