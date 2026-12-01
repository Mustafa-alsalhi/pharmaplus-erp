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
public sealed class UnitsController : ControllerBase
{
    private readonly PharmaPlusDbContext _dbContext;
    private readonly ITenantContext _tenantContext;

    public UnitsController(PharmaPlusDbContext dbContext, ITenantContext tenantContext)
    {
        _dbContext = dbContext;
        _tenantContext = tenantContext;
    }

    public sealed record CreateUnitRequest(string Code, string NameEn, string NameAr);

    [HttpGet]
    [HasPermission(Permissions.MedicinesView)]
    public async Task<IActionResult> GetAll(CancellationToken ct)
    {
        if (!_tenantContext.HasTenant) return Forbid();
        var tenantId = _tenantContext.TenantId!.Value;

        var items = await _dbContext.UnitsOfMeasure
            .AsNoTracking()
            .Where(u => u.TenantId == tenantId)
            .OrderBy(u => u.Code)
            .Select(u => new { u.Id, u.Code, u.NameEn, u.NameAr, u.IsActive })
            .ToListAsync(ct);

        return Ok(items);
    }

    [HttpPost]
    [HasPermission(Permissions.MedicinesCreate)]
    public async Task<IActionResult> Create([FromBody] CreateUnitRequest request, CancellationToken ct)
    {
        if (!_tenantContext.HasTenant) return Forbid();
        var tenantId = _tenantContext.TenantId!.Value;
        var code = request.Code.Trim().ToUpperInvariant();

        if (await _dbContext.UnitsOfMeasure.AnyAsync(u => u.TenantId == tenantId && u.Code == code, ct))
            return Conflict(new { message = $"Unit code '{code}' already exists." });

        var unit = new UnitOfMeasure(tenantId, code, request.NameEn, request.NameAr);
        _dbContext.UnitsOfMeasure.Add(unit);
        await _dbContext.SaveChangesAsync(ct);

        return Created($"/api/v1/units/{unit.Id}", new { unit.Id, unit.Code, unit.NameEn, unit.NameAr, unit.IsActive });
    }
}

