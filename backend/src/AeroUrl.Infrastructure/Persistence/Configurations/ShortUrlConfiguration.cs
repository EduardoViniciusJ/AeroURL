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

            // Optional owner (T16). Deleting a user keeps the links, now without owner.
            builder.Property(shortUrl => shortUrl.OwnerId)
                .HasColumnName("owner_id");

            builder.HasOne<User>()
                .WithMany()
                .HasForeignKey(shortUrl => shortUrl.OwnerId)
                .HasConstraintName("fk_short_urls_users")
                .OnDelete(DeleteBehavior.SetNull);

            // Owner first, then id: one index finds the owner's links already in "newest first" order (T29).
            builder.HasIndex(shortUrl => new { shortUrl.OwnerId, shortUrl.Id })
                .HasDatabaseName("ix_short_urls_owner_id_id");

            // Fast lookup by code and last line of defense against duplicate codes.
            builder.HasIndex(shortUrl => shortUrl.ShortCode)
                .IsUnique()
                .HasDatabaseName("ix_short_urls_short_code");
        }
    }
}