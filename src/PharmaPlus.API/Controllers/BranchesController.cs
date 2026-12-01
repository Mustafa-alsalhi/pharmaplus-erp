using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PharmaPlus.Application.Common.Interfaces;
using PharmaPlus.Domain.Identity;
using PharmaPlus.Domain.Organizations;
using PharmaPlus.Infrastructure.Identity;
using PharmaPlus.Infrastructure.Persistence;

namespace PharmaPlus.API.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
public sealed class BranchesController : ControllerBase
{
    private readonly PharmaPlusDbContext _dbContext;
    private readonly ITenantContext _tenantContext;

    public BranchesController(PharmaPlusDbContext dbContext, ITenantContext tenantContext)
    {
        _dbContext = dbContext;
        _tenantContext = tenantContext;
    }

    public sealed record CreateBranchRequest(
        string Code,
        string NameEn,
        string NameAr,
        string? Address = null,
        string? Phone = null,
        bool IsMainBranch = false);

    public sealed record CreateWarehouseRequest(
        string Code,
        string NameEn,
        string NameAr,
        bool IsDefault = false);

    public sealed record RegisterDeviceRequest(
        string DeviceIdentifier,
        string Name,
        DeviceType DeviceType);

    [HttpGet]
    [HasPermission(Permissions.BranchesManage)]
    public async Task<IActionResult> GetAll(CancellationToken ct)
    {
        if (!_tenantContext.HasTenant)
            return Forbid();

        var tenantId = _tenantContext.TenantId!.Value;

        var branches = await _dbContext.Branches
            .AsNoTracking()
            .Where(b => b.TenantId == tenantId)
            .OrderBy(b => b.Code)
            .Select(b => new
            {
                b.Id,
                b.TenantId,
                b.Code,
                b.NameEn,
                b.NameAr,
                b.Address,
                b.Phone,
                b.IsMainBranch,
                b.IsActive,
                b.AllowNegativeStock
            })
            .ToListAsync(ct);

        return Ok(branches);
    }

    [HttpGet("{id:guid}")]
    [HasPermission(Permissions.BranchesManage)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        if (!_tenantContext.HasTenant)
            return Forbid();

        var tenantId = _tenantContext.TenantId!.Value;

        var branch = await _dbContext.Branches
            .AsNoTracking()
            .Where(b => b.Id == id && b.TenantId == tenantId)
            .Select(b => new
            {
                b.Id,
                b.TenantId,
                b.Code,
                b.NameEn,
                b.NameAr,
                b.Address,
                b.Phone,
                b.IsMainBranch,
                b.IsActive,
                b.AllowNegativeStock,
                Warehouses = b.Warehouses.Select(w => new { w.Id, w.Code, w.NameEn, w.NameAr, w.IsDefault, w.IsActive }),
                Devices = b.Devices.Select(d => new { d.Id, d.DeviceIdentifier, d.Name, d.DeviceType, d.IsTrusted, d.IsActive })
            })
            .FirstOrDefaultAsync(ct);

        return branch is null ? NotFound() : Ok(branch);
    }

    [HttpPost]
    [HasPermission(Permissions.BranchesManage)]
    public async Task<IActionResult> Create([FromBody] CreateBranchRequest request, CancellationToken ct)
    {
        if (!_tenantContext.HasTenant)
            return Forbid();

        var tenantId = _tenantContext.TenantId!.Value;
        var code = request.Code.Trim().ToUpperInvariant();

        if (await _dbContext.Branches.AnyAsync(b => b.TenantId == tenantId && b.Code == code, ct))
            return Conflict(new { message = $"Branch code '{code}' already exists in this tenant." });

        var branch = new Branch(tenantId, code, request.NameEn, request.NameAr, request.IsMainBranch);
        branch.UpdateDetails(request.NameEn, request.NameAr, request.Address, request.Phone, false);

        var defaultWarehouse = new Warehouse(
            tenantId,
            branch.Id,
            $"{code}-WH",
            $"{request.NameEn} Warehouse",
            $"مستودع {request.NameAr}",
            isDefault: true);

        _dbContext.Branches.Add(branch);
        _dbContext.Warehouses.Add(defaultWarehouse);
        await _dbContext.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(GetById), new { id = branch.Id }, new
        {
            branch.Id,
            branch.TenantId,
            branch.Code,
            branch.NameEn,
            branch.NameAr,
            branch.IsMainBranch,
            branch.IsActive
        });
    }

    [HttpPost("{branchId:guid}/warehouses")]
    [HasPermission(Permissions.BranchesManage)]
    public async Task<IActionResult> AddWarehouse(Guid branchId, [FromBody] CreateWarehouseRequest request, CancellationToken ct)
    {
        if (!_tenantContext.HasTenant)
            return Forbid();

        var tenantId = _tenantContext.TenantId!.Value;
        var branchExists = await _dbContext.Branches.AnyAsync(b => b.Id == branchId && b.TenantId == tenantId, ct);
        if (!branchExists)
            return NotFound();

        var warehouse = new Warehouse(tenantId, branchId, request.Code, request.NameEn, request.NameAr, request.IsDefault);
        _dbContext.Warehouses.Add(warehouse);
        await _dbContext.SaveChangesAsync(ct);

        return Created($"/api/v1/branches/{branchId}", new
        {
            warehouse.Id,
            warehouse.BranchId,
            warehouse.Code,
            warehouse.NameEn,
            warehouse.NameAr,
            warehouse.IsDefault
        });
    }

    [HttpPost("{branchId:guid}/devices")]
    [HasPermission(Permissions.BranchesManage)]
    public async Task<IActionResult> RegisterDevice(Guid branchId, [FromBody] RegisterDeviceRequest request, CancellationToken ct)
    {
        if (!_tenantContext.HasTenant)
            return Forbid();

        var tenantId = _tenantContext.TenantId!.Value;
        var branchExists = await _dbContext.Branches.AnyAsync(b => b.Id == branchId && b.TenantId == tenantId, ct);
        if (!branchExists)
            return NotFound();

        var device = new Device(tenantId, branchId, request.DeviceIdentifier, request.Name, request.DeviceType);
        _dbContext.Devices.Add(device);
        await _dbContext.SaveChangesAsync(ct);

        return Created($"/api/v1/branches/{branchId}", new
        {
            device.Id,
            device.BranchId,
            device.DeviceIdentifier,
            device.Name,
            device.DeviceType,
            device.IsTrusted
        });
    }
}

