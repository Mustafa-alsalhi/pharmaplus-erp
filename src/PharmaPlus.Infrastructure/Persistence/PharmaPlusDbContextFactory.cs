using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using PharmaPlus.Application.Common.Interfaces;
using PharmaPlus.Infrastructure.Services;

namespace PharmaPlus.Infrastructure.Persistence;

public sealed class PharmaPlusDbContextFactory : IDesignTimeDbContextFactory<PharmaPlusDbContext>
{
    public PharmaPlusDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<PharmaPlusDbContext>();
        optionsBuilder.UseSqlServer(
            "Server=(localdb)\\mssqllocaldb;Database=PharmaPlusDb;Trusted_Connection=True;TrustServerCertificate=True;",
            sql => sql.MigrationsAssembly(typeof(PharmaPlusDbContext).Assembly.FullName));

        return new PharmaPlusDbContext(
            optionsBuilder.Options,
            new DesignTimeTenantContext(),
            new DesignTimeUserService(),
            new DateTimeProvider());
    }

    private sealed class DesignTimeTenantContext : ITenantContext
    {
        public Guid? TenantId => null;
        public Guid? BranchId => null;
        public bool IsPlatformAdmin => true;
    }

    private sealed class DesignTimeUserService : ICurrentUserService
    {
        public Guid? UserId => null;
        public string? Email => null;
        public string? IpAddress => null;
        public IReadOnlyCollection<string> Permissions => [];
        public bool IsAuthenticated => false;
    }
}

