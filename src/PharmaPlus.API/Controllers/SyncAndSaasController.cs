using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PharmaPlus.Application.Common.Interfaces;
using PharmaPlus.Domain.Identity;
using PharmaPlus.Domain.SaaS;
using PharmaPlus.Infrastructure.Identity;
using PharmaPlus.Infrastructure.Persistence;

namespace PharmaPlus.API.Controllers;

[ApiController]
[Route("api/v1")]
[Authorize]
public sealed class SyncAndSaasController : ControllerBase
{
    private readonly PharmaPlusDbContext _dbContext;
    private readonly ITenantContext _tenantContext;
    private readonly IDateTimeProvider _dateTimeProvider;

    public SyncAndSaasController(
        PharmaPlusDbContext dbContext,
        ITenantContext tenantContext,
        IDateTimeProvider dateTimeProvider)
    {
        _dbContext = dbContext;
        _tenantContext = tenantContext;
        _dateTimeProvider = dateTimeProvider;
    }

    public sealed record SyncPushEvent(Guid EventId, Guid BranchId, string DeviceIdentifier, string EventType, long SequenceNumber);
    public sealed record CreatePlanRequest(string Code, string NameEn, string NameAr, SubscriptionTier Tier, decimal MonthlyPrice, int MaxBranches, int MaxUsers);

    [HttpPost("sync/push")]
    [HasPermission(Permissions.SalesCreate)]
    public async Task<IActionResult> PushOfflineEvents([FromBody] List<SyncPushEvent> events, CancellationToken ct)
    {
        if (!_tenantContext.HasTenant) return Forbid();
        var tenantId = _tenantContext.TenantId!.Value;

        int accepted = 0;
        int duplicates = 0;

        foreach (var ev in events.OrderBy(e => e.SequenceNumber))
        {
            var exists = await _dbContext.SyncInboxMessages.AnyAsync(m => m.EventId == ev.EventId, ct);
            if (exists)
            {
                duplicates++;
                continue;
            }

            _dbContext.SyncInboxMessages.Add(new SyncInboxMessage(
                ev.EventId, tenantId, ev.BranchId, ev.DeviceIdentifier, ev.EventType, ev.SequenceNumber));
            accepted++;
        }

        await _dbContext.SaveChangesAsync(ct);

        return Ok(new { Accepted = accepted, DuplicatesSkipped = duplicates });
    }

    [HttpGet("sync/outbox")]
    [HasPermission(Permissions.SettingsManage)]
    public async Task<IActionResult> GetOutbox([FromQuery] int take = 50, CancellationToken ct = default)
    {
        if (!_tenantContext.HasTenant) return Forbid();
        var tenantId = _tenantContext.TenantId!.Value;

        var messages = await _dbContext.SyncOutboxMessages.AsNoTracking()
            .Where(m => m.TenantId == tenantId)
            .OrderByDescending(m => m.OccurredAtUtc)
            .Take(Math.Clamp(take, 1, 200))
            .ToListAsync(ct);

        return Ok(messages);
    }

    [HttpGet("saas/plans")]
    [AllowAnonymous]
    public async Task<IActionResult> GetPlans(CancellationToken ct)
    {
        var plans = await _dbContext.SubscriptionPlans.AsNoTracking()
            .Where(p => p.IsActive)
            .OrderBy(p => p.MonthlyPrice)
            .ToListAsync(ct);
        return Ok(plans);
    }

    [HttpPost("saas/plans")]
    [Authorize(Roles = SystemRoles.PlatformSuperAdmin)]
    public async Task<IActionResult> CreatePlan([FromBody] CreatePlanRequest request, CancellationToken ct)
    {
        var plan = new SubscriptionPlan(request.Code, request.NameEn, request.NameAr, request.Tier, request.MonthlyPrice, request.MaxBranches, request.MaxUsers);
        _dbContext.SubscriptionPlans.Add(plan);
        await _dbContext.SaveChangesAsync(ct);
        return Created($"/api/v1/saas/plans/{plan.Id}", plan);
    }

    [HttpGet("saas/subscription")]
    [HasPermission(Permissions.SettingsManage)]
    public async Task<IActionResult> GetCurrentSubscription(CancellationToken ct)
    {
        if (!_tenantContext.HasTenant) return Forbid();
        var tenantId = _tenantContext.TenantId!.Value;

        var sub = await _dbContext.TenantSubscriptions.AsNoTracking()
            .Include(s => s.Plan)
            .Where(s => s.TenantId == tenantId)
            .OrderByDescending(s => s.ExpiresAtUtc)
            .FirstOrDefaultAsync(ct);

        if (sub is null) return NotFound();

        return Ok(new
        {
            sub.Id,
            Plan = sub.Plan.NameEn,
            sub.Status,
            sub.StartsAtUtc,
            sub.ExpiresAtUtc,
            sub.MaxBranches,
            sub.MaxUsers,
            IsEntitled = sub.IsEntitled(_dateTimeProvider.UtcNow)
        });
    }
}

