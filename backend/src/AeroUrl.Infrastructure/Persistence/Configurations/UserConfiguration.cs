using AeroUrl.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AeroUrl.Infrastructure.Persistence.Configurations
{
    public class UserConfiguration : IEntityTypeConfiguration<User>
    {
        public void Configure(EntityTypeBuilder<User> builder)
        {
            builder.ToTable("users");

            builder.HasKey(user => user.Id)
                .HasName("pk_users");

            builder.Property(user => user.Id)
                .HasColumnName("id")
                .UseIdentityAlwaysColumn();

            builder.Property(user => user.DisplayName)
                .HasColumnName("display_name")
                .HasMaxLength(User.MaxDisplayNameLength)
                .IsRequired();

            builder.Property(user => user.CreatedAt)
                .HasColumnName("created_at")
                .IsRequired();

            // EF fills the private list behind the read-only Logins property.
            builder.HasMany(user => user.Logins)
                .WithOne()
                .HasForeignKey(login => login.UserId)
                .HasConstraintName("fk_user_logins_users")
                .OnDelete(DeleteBehavior.Cascade);

            builder.Navigation(user => user.Logins)
                .UsePropertyAccessMode(PropertyAccessMode.Field);
        }
    }
}