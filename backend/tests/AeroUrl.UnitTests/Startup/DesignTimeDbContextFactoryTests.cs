using AeroUrl.Api.Startup;
using AeroUrl.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

namespace AeroUrl.UnitTests.Startup
{
    public class DesignTimeDbContextFactoryTests
    {
        [Fact]
        public void CreateDbContext_UsesOnlyThePostgresConnection()
        {
            DesignTimeDbContextFactory factory = new DesignTimeDbContextFactory();

            // Arguments come last, so they win over user-secrets and environment variables.
            using (AeroUrlDbContext context = factory.CreateDbContext(
                new[] { "--ConnectionStrings:Postgres=Host=db.test;Database=aerourl_test;Username=u;Password=p" }))
            {
                Assert.Contains("Host=db.test", context.Database.GetConnectionString());
            }
        }
    }
}