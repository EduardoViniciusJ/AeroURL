using AeroUrl.Domain.Entities;

using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace AeroUrl.Infrastructure.Persistence
{
    // IDataProtectionKeyContext: the session cookie keys are stored here too (T15).
    public class AeroUrlDbContext : DbContext, IDataProtectionKeyContext
    {
        public AeroUrlDbContext(DbContextOptions<AeroUrlDbContext> options)
            : base(options)
        {
        }

        public DbSet<ShortUrl> ShortUrls
        {
            get { return Set<ShortUrl>(); }
        }

        public DbSet<User> Users
        {
            get { return Set<User>(); }
        }

        public DbSet<DataProtectionKey> DataProtectionKeys
        {
            get { return Set<DataProtectionKey>(); }
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // Applies every IEntityTypeConfiguration found in this project.
            modelBuilder.ApplyConfigurationsFromAssembly(typeof(AeroUrlDbContext).Assembly);
        }
    }
}