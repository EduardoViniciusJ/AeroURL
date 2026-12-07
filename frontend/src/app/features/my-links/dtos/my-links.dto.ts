// Answer of GET /api/urls (T29). No internal id: the short code identifies the link.
export interface MyLinkDto {
  shortCode: string;
  shortUrl: string;
  originalUrl: string;
  clickCount: number;
  lastClickedAt: string | null;
  createdAt: string;
}

export interface MyLinksPageDto {
  items: MyLinkDto[];
  nextCursor: string | null;
}
