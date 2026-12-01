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
[Route("api/v1/medicine-categories")]
[Authorize]
public sealed class MedicineCategoriesController : ControllerBase
{
    private readonly PharmaPlusDbContext _dbContext;
    private readonly ITenantContext _tenantContext;

    public MedicineCategoriesController(PharmaPlusDbContext dbContext, ITenantContext tenantContext)
    {
        _dbContext = dbContext;
        _tenantContext = tenantContext;
    }

    public sealed record CreateCategoryRequest(string Code, string NameEn, string NameAr, Guid? ParentCategoryId = null);

    [HttpGet]
    [HasPermission(Permissions.MedicinesView)]
    public async Task<IActionResult> GetAll(CancellationToken ct)
    {
        if (!_tenantContext.HasTenant) return Forbid();
        var tenantId = _tenantContext.TenantId!.Value;

        var items = await _dbContext.MedicineCategories
            .AsNoTracking()
            .Where(c => c.TenantId == tenantId)
            .OrderBy(c => c.NameEn)
            .Select(c => new { c.Id, c.Code, c.NameEn, c.NameAr, c.ParentCategoryId, c.IsActive })
            .ToListAsync(ct);

        return Ok(items);
    }

    [HttpPost]
    [HasPermission(Permissions.MedicinesCreate)]
    public async Task<IActionResult> Create([FromBody] CreateCategoryRequest request, CancellationToken ct)
    {
        if (!_tenantContext.HasTenant) return Forbid();
        var tenantId = _tenantContext.TenantId!.Value;
        var code = request.Code.Trim().ToUpperInvariant();

        if (await _dbContext.MedicineCategories.AnyAsync(c => c.TenantId == tenantId && c.Code == code, ct))
            return Conflict(new { message = $"Category code '{code}' already exists." });

        var category = new MedicineCategory(tenantId, code, request.NameEn, request.NameAr, request.ParentCategoryId);
        _dbContext.MedicineCategories.Add(category);
        await _dbContext.SaveChangesAsync(ct);

        return Created($"/api/v1/medicine-categories/{category.Id}", new
        {
            category.Id,
            category.Code,
            category.NameEn,
            category.NameAr,
            category.ParentCategoryId,
            category.IsActive
        });
    }
}

