using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace KMS.Infrastructure.Persistence;

public sealed class DesignTimeContextFactory : IDesignTimeDbContextFactory<KmsDbContext>
{
    public KmsDbContext CreateDbContext(string[] args)
    {
        var connection = Environment.GetEnvironmentVariable("ConnectionStrings__Kms")
            ?? throw new InvalidOperationException("Set ConnectionStrings__Kms for EF tooling.");
        return new KmsDbContext(new DbContextOptionsBuilder<KmsDbContext>().UseSqlServer(connection).Options);
    }
}
