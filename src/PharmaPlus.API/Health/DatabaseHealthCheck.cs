using Microsoft.Extensions.Diagnostics.HealthChecks;
using PharmaPlus.Infrastructure.Persistence;

namespace PharmaPlus.API.Health;

public sealed class DatabaseHealthCheck : IHealthCheck
{
    private readonly PharmaPlusDbContext _dbContext;

    public DatabaseHealthCheck(PharmaPlusDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var canConnect = await _dbContext.Database.CanConnectAsync(cancellationToken);
            return canConnect
                ? HealthCheckResult.Healthy("SQL Server database is reachable.")
                : HealthCheckResult.Unhealthy("SQL Server database is unreachable.");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("Database health check failed.", ex);
        }
    }
}

