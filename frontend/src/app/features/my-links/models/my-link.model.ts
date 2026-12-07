import { ShortLink } from '../../shorten/models/short-link.model';
import { MyLinkDto } from '../dtos/my-links.dto';

export interface MyLink {
  shortCode: string;
  shortUrl: string;
  originalUrl: string;
  clickCount: number;
  lastClickedAt: Date | null;
  createdAt: Date;
}

export function toMyLink(dto: MyLinkDto): MyLink {
  return {
    shortCode: dto.shortCode,
    shortUrl: dto.shortUrl,
    originalUrl: dto.originalUrl,
    clickCount: dto.clickCount,
    lastClickedAt: dto.lastClickedAt ? new Date(dto.lastClickedAt) : null,
    createdAt: new Date(dto.createdAt),
  };
}

// A link just created on this page: no clicks yet.
export function fromShortLink(link: ShortLink): MyLink {
  return { ...link, clickCount: 0, lastClickedAt: null };
}
