using AeroUrl.Domain.Entities;

using Microsoft.EntityFrameworkCore;

namespace AeroUrl.Infrastructure.Persistence
{
    public class AeroUrlDbContext : DbContext
    {
        public AeroUrlDbContext(DbContextOptions<AeroUrlDbContext> options)
            : base(options)
        {
        }

        public DbSet<ShortUrl> ShortUrls
        {
            get { return Set<ShortUrl>(); }
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // Applies every IEntityTypeConfiguration found in this project.
            modelBuilder.ApplyConfigurationsFromAssembly(typeof(AeroUrlDbContext).Assembly);
        }
    }
}