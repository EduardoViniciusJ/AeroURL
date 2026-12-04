using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AeroUrl.Infrastructure.Persistence.Configurations
{
    // Keys that encrypt the session cookie (T15). In the database, a restart does not log anyone out.
    public class DataProtectionKeyConfiguration : IEntityTypeConfiguration<DataProtectionKey>
    {
        public void Configure(EntityTypeBuilder<DataProtectionKey> builder)
        {
            builder.ToTable("data_protection_keys");

            builder.HasKey(key => key.Id)
                .HasName("pk_data_protection_keys");

            builder.Property(key => key.Id)
                .HasColumnName("id")
                .UseIdentityAlwaysColumn();

            builder.Property(key => key.FriendlyName)
                .HasColumnName("friendly_name");

            builder.Property(key => key.Xml)
                .HasColumnName("xml");
        }
    }
}