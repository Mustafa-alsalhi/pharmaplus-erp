using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PharmaPlus.Application.Common.Interfaces;
using PharmaPlus.Domain.Identity;
using PharmaPlus.Domain.Inventory;
using PharmaPlus.Infrastructure.Identity;
using PharmaPlus.Infrastructure.Persistence;

namespace PharmaPlus.API.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
public sealed class InventoryController : ControllerBase
{
    private readonly PharmaPlusDbContext _dbContext;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUserService _currentUserService;
    private readonly IDateTimeProvider _dateTimeProvider;

    public InventoryController(
        PharmaPlusDbContext dbContext,
        ITenantContext tenantContext,
        ICurrentUserService currentUserService,
        IDateTimeProvider dateTimeProvider)
    {
        _dbContext = dbContext;
        _tenantContext = tenantContext;
        _currentUserService = currentUserService;
        _dateTimeProvider = dateTimeProvider;
    }

    public sealed record AdjustStockRequest(Guid BatchId, decimal QuantityDelta, string Reason);

    [HttpGet("batches")]
    [HasPermission(Permissions.InventoryView)]
    public async Task<IActionResult> GetBatches([FromQuery] Guid? medicineId = null, [FromQuery] Guid? warehouseId = null, CancellationToken ct = default)
    {
        if (!_tenantContext.HasTenant) return Forbid();
        var tenantId = _tenantContext.TenantId!.Value;

        var query = _dbContext.Batches.AsNoTracking().Where(b => b.TenantId == tenantId);
        if (medicineId.HasValue) query = query.Where(b => b.MedicineId == medicineId.Value);
        if (warehouseId.HasValue) query = query.Where(b => b.WarehouseId == warehouseId.Value);

        var batches = await query
            .OrderBy(b => b.ExpiryDate)
            .Select(b => new
            {
                b.Id,
                b.BranchId,
                b.WarehouseId,
                b.MedicineId,
                b.BatchNumber,
                b.ExpiryDate,
                b.ReceivedQuantity,
                b.AvailableQuantity,
                b.UnitCost,
                b.SellingPrice,
                b.Status
            })
            .ToListAsync(ct);

        return Ok(batches);
    }

    [HttpGet("alerts")]
    [HasPermission(Permissions.InventoryView)]
    public async Task<IActionResult> GetAlerts([FromQuery] int nearExpiryDays = 90, CancellationToken ct = default)
    {
        if (!_tenantContext.HasTenant) return Forbid();
        var tenantId = _tenantContext.TenantId!.Value;
        var today = DateOnly.FromDateTime(_dateTimeProvider.UtcNow.UtcDateTime);
        var threshold = today.AddDays(Math.Max(1, nearExpiryDays));

        var expiredBatches = await _dbContext.Batches.AsNoTracking()
            .Where(b => b.TenantId == tenantId && b.AvailableQuantity > 0 && b.ExpiryDate <= today)
            .Select(b => new { b.Id, b.MedicineId, b.BatchNumber, b.ExpiryDate, b.AvailableQuantity })
            .ToListAsync(ct);

        var nearExpiryBatches = await _dbContext.Batches.AsNoTracking()
            .Where(b => b.TenantId == tenantId && b.AvailableQuantity > 0 && b.ExpiryDate > today && b.ExpiryDate <= threshold)
            .Select(b => new { b.Id, b.MedicineId, b.BatchNumber, b.ExpiryDate, b.AvailableQuantity })
            .ToListAsync(ct);

        var stockByMedicine = await _dbContext.Batches.AsNoTracking()
            .Where(b => b.TenantId == tenantId && b.Status == BatchStatus.Active && b.ExpiryDate > today)
            .GroupBy(b => b.MedicineId)
            .Select(g => new { MedicineId = g.Key, TotalAvailable = g.Sum(x => x.AvailableQuantity) })
            .ToDictionaryAsync(x => x.MedicineId, x => x.TotalAvailable, ct);

        var lowStock = await _dbContext.Medicines.AsNoTracking()
            .Where(m => m.TenantId == tenantId && m.IsActive && m.ReorderLevel > 0)
            .Select(m => new { m.Id, m.SKU, m.EnglishName, m.ArabicName, m.ReorderLevel })
            .ToListAsync(ct);

        var lowStockAlerts = lowStock
            .Select(m => new
            {
                m.Id,
                m.SKU,
                m.EnglishName,
                m.ArabicName,
                m.ReorderLevel,
                Available = stockByMedicine.GetValueOrDefault(m.Id, 0m)
            })
            .Where(x => x.Available <= x.ReorderLevel)
            .ToList();

        return Ok(new
        {
            ExpiredCount = expiredBatches.Count,
            ExpiredBatches = expiredBatches,
            NearExpiryCount = nearExpiryBatches.Count,
            NearExpiryBatches = nearExpiryBatches,
            LowStockCount = lowStockAlerts.Count,
            LowStockMedicines = lowStockAlerts
        });
    }

    [HttpPost("adjustments")]
    [HasPermission(Permissions.InventoryAdjust)]
    public async Task<IActionResult> AdjustStock([FromBody] AdjustStockRequest request, CancellationToken ct)
    {
        if (!_tenantContext.HasTenant) return Forbid();
        if (request.QuantityDelta == 0) return BadRequest(new { message = "QuantityDelta cannot be zero." });

        var tenantId = _tenantContext.TenantId!.Value;
        var batch = await _dbContext.Batches.FirstOrDefaultAsync(b => b.Id == request.BatchId && b.TenantId == tenantId, ct);
        if (batch is null) return NotFound();

        if (request.QuantityDelta < 0)
            batch.Deduct(Math.Abs(request.QuantityDelta));
        else
            batch.Restore(request.QuantityDelta);

        var tx = new InventoryTransaction(
            tenantId,
            batch.BranchId,
            batch.WarehouseId,
            batch.MedicineId,
            batch.Id,
            request.QuantityDelta > 0 ? InventoryTransactionType.AdjustmentIn : InventoryTransactionType.AdjustmentOut,
            request.QuantityDelta,
            batch.AvailableQuantity,
            batch.UnitCost,
            "StockAdjustment",
            batch.Id,
            _currentUserService.UserId,
            request.Reason);

        _dbContext.InventoryTransactions.Add(tx);
        await _dbContext.SaveChangesAsync(ct);

        return Ok(new { batch.Id, batch.AvailableQuantity, TransactionId = tx.Id });
    }

    [HttpGet("movements")]
    [HasPermission(Permissions.InventoryView)]
    public async Task<IActionResult> GetMovements([FromQuery] Guid? medicineId = null, [FromQuery] int take = 50, CancellationToken ct = default)
    {
        if (!_tenantContext.HasTenant) return Forbid();
        var tenantId = _tenantContext.TenantId!.Value;

        var query = _dbContext.InventoryTransactions.AsNoTracking().Where(t => t.TenantId == tenantId);
        if (medicineId.HasValue) query = query.Where(t => t.MedicineId == medicineId.Value);

        var items = await query
            .OrderByDescending(t => t.OccurredAtUtc)
            .Take(Math.Clamp(take, 1, 200))
            .ToListAsync(ct);

        return Ok(items);
    }
}

