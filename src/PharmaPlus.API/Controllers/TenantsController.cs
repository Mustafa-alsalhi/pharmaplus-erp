using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PharmaPlus.Application.Common.Models;
using PharmaPlus.Domain.Identity;
using PharmaPlus.Domain.Organizations;
using PharmaPlus.Infrastructure.Persistence;

namespace PharmaPlus.API.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Authorize(Roles = SystemRoles.PlatformSuperAdmin)]
public sealed class TenantsController : ControllerBase
{
    private readonly PharmaPlusDbContext _dbContext;

    public TenantsController(PharmaPlusDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public sealed record CreateTenantRequest(
        string Code,
        string NameEn,
        string NameAr,
        string DefaultCurrencyCode = "USD",
        string CountryCode = "YE",
        string TimeZoneId = "Asia/Aden",
        string? Phone = null,
        string? Email = null);

    public sealed record TenantDto(
        Guid Id,
        string Code,
        string NameEn,
        string NameAr,
        string DefaultCurrencyCode,
        string CountryCode,
        bool IsActive,
        DateTimeOffset CreatedAtUtc);

    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<TenantDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        pageNumber = Math.Max(1, pageNumber);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = _dbContext.Tenants.AsNoTracking().OrderBy(t => t.NameEn);
        var total = await query.CountAsync(ct);

        var items = await query
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(t => new TenantDto(
                t.Id, t.Code, t.NameEn, t.NameAr,
                t.DefaultCurrencyCode, t.CountryCode, t.IsActive, t.CreatedAtUtc))
            .ToListAsync(ct);

        return Ok(new PagedResult<TenantDto>(items, total, pageNumber, pageSize));
    }

    [HttpPost]
    [ProducesResponseType(typeof(TenantDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create([FromBody] CreateTenantRequest request, CancellationToken ct)
    {
        var normalizedCode = request.Code.Trim().ToUpperInvariant();
        if (await _dbContext.Tenants.AnyAsync(t => t.Code == normalizedCode, ct))
            return Conflict(new { message = $"Tenant code '{normalizedCode}' already exists." });

        var tenant = new Tenant(
            request.Code,
            request.NameEn,
            request.NameAr,
            request.DefaultCurrencyCode,
            request.CountryCode,
            request.TimeZoneId);

        tenant.UpdateDetails(request.NameEn, request.NameAr, request.Phone, request.Email, null);

        var mainBranch = new Branch(tenant.Id, "MAIN", "Main Branch", "الفرع الرئيسي", isMainBranch: true);
        var defaultWarehouse = new Warehouse(tenant.Id, mainBranch.Id, "MAIN-WH", "Main Warehouse", "المستودع الرئيسي", isDefault: true);

        _dbContext.Tenants.Add(tenant);
        _dbContext.Branches.Add(mainBranch);
        _dbContext.Warehouses.Add(defaultWarehouse);

        await _dbContext.SaveChangesAsync(ct);

        var dto = new TenantDto(
            tenant.Id, tenant.Code, tenant.NameEn, tenant.NameAr,
            tenant.DefaultCurrencyCode, tenant.CountryCode, tenant.IsActive, tenant.CreatedAtUtc);

        return CreatedAtAction(nameof(GetAll), new { id = tenant.Id }, dto);
    }

    [HttpPatch("{id:guid}/status")]
    public async Task<IActionResult> SetStatus(Guid id, [FromQuery] bool isActive, CancellationToken ct)
    {
        var tenant = await _dbContext.Tenants.FirstOrDefaultAsync(t => t.Id == id, ct);
        if (tenant is null)
            return NotFound();

        if (isActive) tenant.Activate();
        else tenant.Deactivate();

        await _dbContext.SaveChangesAsync(ct);
        return NoContent();
    }
}

