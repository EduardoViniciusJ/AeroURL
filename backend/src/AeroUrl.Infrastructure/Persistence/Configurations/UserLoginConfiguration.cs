using AeroUrl.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AeroUrl.Infrastructure.Persistence.Configurations
{
    public class UserLoginConfiguration : IEntityTypeConfiguration<UserLogin>
    {
        public void Configure(EntityTypeBuilder<UserLogin> builder)
        {
            builder.ToTable("user_logins");

            builder.HasKey(login => login.Id)
                .HasName("pk_user_logins");

            builder.Property(login => login.Id)
                .HasColumnName("id")
                .UseIdentityAlwaysColumn();

            builder.Property(login => login.UserId)
                .HasColumnName("user_id")
                .IsRequired();

            // Stored as text ("google", "github"): readable in the database and safe if the enum is reordered.
            builder.Property(login => login.Provider)
                .HasColumnName("provider")
                .HasMaxLength(20)
                .HasConversion(
                    provider => provider.ToString().ToLowerInvariant(),
                    value => Enum.Parse<LoginProvider>(value, true))
                .IsRequired();

            builder.Property(login => login.ProviderUserId)
                .HasColumnName("provider_user_id")
                .HasMaxLength(UserLogin.MaxProviderUserIdLength)
                .IsRequired();

            builder.Property(login => login.CreatedAt)
                .HasColumnName("created_at")
                .IsRequired();

            // One provider account belongs to one user only; also the lookup used at every login.
            builder.HasIndex(login => new { login.Provider, login.ProviderUserId })
                .IsUnique()
                .HasDatabaseName("ix_user_logins_provider_provider_user_id");

            builder.HasIndex(login => login.UserId)
                .HasDatabaseName("ix_user_logins_user_id");
        }
    }
}