// Body and answer of POST /api/shorten, exactly as the API sends them.
export interface ShortenUrlRequestDto {
  url: string;
}

export interface ShortenUrlResponseDto {
  shortCode: string;
  shortUrl: string;
  originalUrl: string;
  createdAt: string;
}
