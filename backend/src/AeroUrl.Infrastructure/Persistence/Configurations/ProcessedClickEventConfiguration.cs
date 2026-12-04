using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AeroUrl.Infrastructure.Persistence.Configurations
{
    public class ProcessedClickEventConfiguration : IEntityTypeConfiguration<ProcessedClickEvent>
    {
        public void Configure(EntityTypeBuilder<ProcessedClickEvent> builder)
        {
            builder.ToTable("processed_click_events");

            // The primary key is what blocks a repeated event (ON CONFLICT DO NOTHING).
            builder.HasKey(processed => processed.EventId)
                .HasName("pk_processed_click_events");

            builder.Property(processed => processed.EventId)
                .HasColumnName("event_id")
                .ValueGeneratedNever();

            builder.Property(processed => processed.ProcessedAt)
                .HasColumnName("processed_at")
                .IsRequired();

            // The cleanup deletes by date.
            builder.HasIndex(processed => processed.ProcessedAt)
                .HasDatabaseName("ix_processed_click_events_processed_at");
        }
    }
}