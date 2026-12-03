using AeroUrl.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AeroUrl.Infrastructure.Persistence.Configurations
{
    public class ShortUrlConfiguration : IEntityTypeConfiguration<ShortUrl>
    {
        public void Configure(EntityTypeBuilder<ShortUrl> builder)
        {
            builder.ToTable("short_urls");

            builder.HasKey(shortUrl => shortUrl.Id)
                .HasName("pk_short_urls");

            // The id comes from Redis (INCR), never from the database.
            builder.Property(shortUrl => shortUrl.Id)
                .HasColumnName("id")
                .ValueGeneratedNever();

            builder.Property(shortUrl => shortUrl.ShortCode)
                .HasColumnName("short_code")
                .HasMaxLength(ShortUrl.MaxShortCodeLength)
                .IsRequired();

            builder.Property(shortUrl => shortUrl.OriginalUrl)
                .HasColumnName("original_url")
                .IsRequired();

            builder.Property(shortUrl => shortUrl.CreatedAt)
                .HasColumnName("created_at")
                .IsRequired();

            builder.Property(shortUrl => shortUrl.ClickCount)
                .HasColumnName("click_count")
                .IsRequired();

            builder.Property(shortUrl => shortUrl.LastClickedAt)
                .HasColumnName("last_clicked_at");

            // Fast lookup by code and last line of defense against duplicate codes.
            builder.HasIndex(shortUrl => shortUrl.ShortCode)
                .IsUnique()
                .HasDatabaseName("ix_short_urls_short_code");
        }
    }
}