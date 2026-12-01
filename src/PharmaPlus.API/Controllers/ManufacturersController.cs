using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PharmaPlus.Application.Common.Interfaces;
using PharmaPlus.Domain.Identity;
using PharmaPlus.Domain.Medicines;
using PharmaPlus.Infrastructure.Identity;
using PharmaPlus.Infrastructure.Persistence;

namespace PharmaPlus.API.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
public sealed class ManufacturersController : ControllerBase
{
    private readonly PharmaPlusDbContext _dbContext;
    private readonly ITenantContext _tenantContext;

    public ManufacturersController(PharmaPlusDbContext dbContext, ITenantContext tenantContext)
    {
        _dbContext = dbContext;
        _tenantContext = tenantContext;
    }

    public sealed record CreateManufacturerRequest(string Code, string NameEn, string NameAr, string? Country = null);

    [HttpGet]
    [HasPermission(Permissions.MedicinesView)]
    public async Task<IActionResult> GetAll(CancellationToken ct)
    {
        if (!_tenantContext.HasTenant) return Forbid();
        var tenantId = _tenantContext.TenantId!.Value;

        var items = await _dbContext.Manufacturers
            .AsNoTracking()
            .Where(m => m.TenantId == tenantId)
            .OrderBy(m => m.NameEn)
            .Select(m => new { m.Id, m.Code, m.NameEn, m.NameAr, m.Country, m.IsActive })
            .ToListAsync(ct);

        return Ok(items);
    }

    [HttpPost]
    [HasPermission(Permissions.MedicinesCreate)]
    public async Task<IActionResult> Create([FromBody] CreateManufacturerRequest request, CancellationToken ct)
    {
        if (!_tenantContext.HasTenant) return Forbid();
        var tenantId = _tenantContext.TenantId!.Value;
        var code = request.Code.Trim().ToUpperInvariant();

        if (await _dbContext.Manufacturers.AnyAsync(m => m.TenantId == tenantId && m.Code == code, ct))
            return Conflict(new { message = $"Manufacturer code '{code}' already exists." });

        var manufacturer = new Manufacturer(tenantId, code, request.NameEn, request.NameAr, request.Country);
        _dbContext.Manufacturers.Add(manufacturer);
        await _dbContext.SaveChangesAsync(ct);

        return Created($"/api/v1/manufacturers/{manufacturer.Id}", new
        {
            manufacturer.Id,
            manufacturer.Code,
            manufacturer.NameEn,
            manufacturer.NameAr,
            manufacturer.Country,
            manufacturer.IsActive
        });
    }
}

