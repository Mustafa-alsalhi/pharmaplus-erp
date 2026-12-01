using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PharmaPlus.Application.Common.Interfaces;
using PharmaPlus.Domain.Identity;
using PharmaPlus.Domain.Inventory;
using PharmaPlus.Domain.Sales;
using PharmaPlus.Infrastructure.Identity;
using PharmaPlus.Infrastructure.Persistence;

namespace PharmaPlus.API.Controllers;

[ApiController]
[Route("api/v1/reports")]
[Authorize]
public sealed class DashboardAndReportsController : ControllerBase
{
    private readonly PharmaPlusDbContext _dbContext;
    private readonly ITenantContext _tenantContext;
    private readonly IDateTimeProvider _dateTimeProvider;

    public DashboardAndReportsController(
        PharmaPlusDbContext dbContext,
        ITenantContext tenantContext,
        IDateTimeProvider dateTimeProvider)
    {
        _dbContext = dbContext;
        _tenantContext = tenantContext;
        _dateTimeProvider = dateTimeProvider;
    }

    [HttpGet("dashboard-summary")]
    [HasPermission(Permissions.ReportsView)]
    public async Task<IActionResult> GetDashboardSummary([FromQuery] Guid? branchId = null, CancellationToken ct = default)
    {
        Guid tenantId;
        if (_tenantContext.HasTenant)
        {
            tenantId = _tenantContext.TenantId!.Value;
        }
        else if (_tenantContext.IsPlatformAdmin)
        {
            var firstTenantId = await _dbContext.Tenants.AsNoTracking()
                .Where(t => t.IsActive)
                .Select(t => (Guid?)t.Id)
                .FirstOrDefaultAsync(ct);

            if (!firstTenantId.HasValue)
                return Ok(new
                {
                    TodaySalesTotal = 0m,
                    TodayGrossProfit = 0m,
                    TodayInvoicesCount = 0,
                    CurrentInventoryValue = 0m,
                    ExpiredInventoryValue = 0m,
                    SupplierPayablesTotal = 0m,
                    ActiveBranchesCount = 0,
                    ActiveMedicinesCount = 0,
                    NearExpiryCount = 0,
                    LowStockCount = 0,
                    SalesTrend = Array.Empty<object>(),
                    CategoryBreakdown = Array.Empty<object>(),
                    RecentInvoices = Array.Empty<object>(),
                    ExpiryAlerts = Array.Empty<object>()
                });

            tenantId = firstTenantId.Value;
        }
        else
        {
            return Forbid();
        }
        var utcNow = _dateTimeProvider.UtcNow;
        var todayStart = new DateTimeOffset(utcNow.UtcDateTime.Date, TimeSpan.Zero);
        var sevenDaysAgo = todayStart.AddDays(-6);
        var today = DateOnly.FromDateTime(utcNow.UtcDateTime);
        var nearExpiryThreshold = today.AddDays(90);

        var salesQuery = _dbContext.Sales.AsNoTracking()
            .Where(s => s.TenantId == tenantId && s.Status != SaleStatus.Cancelled);
        if (branchId.HasValue) salesQuery = salesQuery.Where(s => s.BranchId == branchId.Value);

        var todaySales = await salesQuery
            .Where(s => s.SoldAtUtc >= todayStart)
            .GroupBy(_ => 1)
            .Select(g => new { Total = g.Sum(x => x.GrandTotal), Cost = g.Sum(x => x.TotalCost), Count = g.Count() })
            .FirstOrDefaultAsync(ct);

        var batchQuery = _dbContext.Batches.AsNoTracking()
            .Where(b => b.TenantId == tenantId && b.AvailableQuantity > 0);
        if (branchId.HasValue) batchQuery = batchQuery.Where(b => b.BranchId == branchId.Value);

        var activeBatches = await batchQuery.ToListAsync(ct);

        var inventoryValue = activeBatches
            .Where(b => b.Status == BatchStatus.Active && b.ExpiryDate > today)
            .Sum(b => b.AvailableQuantity * b.UnitCost);

        var expiredValue = activeBatches
            .Where(b => b.ExpiryDate <= today)
            .Sum(b => b.AvailableQuantity * b.UnitCost);

        var nearExpiryBatches = activeBatches
            .Where(b => b.Status == BatchStatus.Active && b.ExpiryDate > today && b.ExpiryDate <= nearExpiryThreshold)
            .OrderBy(b => b.ExpiryDate)
            .Take(6)
            .ToList();

        var supplierPayables = await _dbContext.Suppliers.AsNoTracking()
            .Where(s => s.TenantId == tenantId)
            .SumAsync(s => s.CurrentBalance, ct);

        var branchesCount = await _dbContext.Branches.AsNoTracking()
            .CountAsync(b => b.TenantId == tenantId && b.IsActive, ct);

        var medicinesCount = await _dbContext.Medicines.AsNoTracking()
            .CountAsync(m => m.TenantId == tenantId && m.IsActive, ct);

        // 7-day sales & profit trend
        var recentSalesData = await salesQuery
            .Where(s => s.SoldAtUtc >= sevenDaysAgo)
            .Select(s => new { s.SoldAtUtc, s.GrandTotal, s.TotalCost })
            .ToListAsync(ct);

        var salesTrend = Enumerable.Range(0, 7).Select(offset =>
        {
            var day = todayStart.AddDays(offset).UtcDateTime.Date;
            var daySales = recentSalesData.Where(s => s.SoldAtUtc.UtcDateTime.Date == day).ToList();
            var rev = daySales.Sum(s => s.GrandTotal);
            var profit = rev - daySales.Sum(s => s.TotalCost);
            return new
            {
                Date = day.ToString("MM-dd"),
                Revenue = rev,
                GrossProfit = profit,
                Count = daySales.Count
            };
        }).ToList();

        // Inventory value by category
        var medCategories = await _dbContext.Medicines.AsNoTracking()
            .Where(m => m.TenantId == tenantId)
            .Select(m => new
            {
                m.Id,
                m.EnglishName,
                m.ArabicName,
                CategoryEn = m.Category.NameEn,
                CategoryAr = m.Category.NameAr,
                m.ReorderLevel
            })
            .ToDictionaryAsync(m => m.Id, ct);

        var categoryBreakdown = activeBatches
            .Where(b => b.Status == BatchStatus.Active && b.ExpiryDate > today)
            .GroupBy(b => medCategories.TryGetValue(b.MedicineId, out var med) ? med.CategoryEn : "Other")
            .Select(g => new
            {
                CategoryEn = g.Key,
                CategoryAr = medCategories.Values.FirstOrDefault(m => m.CategoryEn == g.Key)?.CategoryAr ?? g.Key,
                Value = g.Sum(b => b.AvailableQuantity * b.UnitCost),
                Quantity = g.Sum(b => b.AvailableQuantity)
            })
            .OrderByDescending(x => x.Value)
            .ToList();

        // Low stock count
        var stockByMed = activeBatches
            .Where(b => b.Status == BatchStatus.Active && b.ExpiryDate > today)
            .GroupBy(b => b.MedicineId)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.AvailableQuantity));

        var lowStockCount = medCategories.Values
            .Count(m => m.ReorderLevel > 0 && stockByMed.GetValueOrDefault(m.Id, 0m) <= m.ReorderLevel);

        // Recent invoices
        var recentInvoices = await salesQuery
            .OrderByDescending(s => s.SoldAtUtc)
            .Take(5)
            .Select(s => new { s.Id, s.InvoiceNumber, s.GrandTotal, s.Status, s.SoldAtUtc })
            .ToListAsync(ct);

        // Near expiry alerts with medicine names
        var expiryAlerts = nearExpiryBatches.Select(b =>
        {
            medCategories.TryGetValue(b.MedicineId, out var med);
            return new
            {
                b.Id,
                b.BatchNumber,
                b.ExpiryDate,
                b.AvailableQuantity,
                MedicineEn = med?.EnglishName ?? "-",
                MedicineAr = med?.ArabicName ?? "-"
            };
        }).ToList();

        return Ok(new
        {
            TodaySalesTotal = todaySales?.Total ?? 0m,
            TodayGrossProfit = (todaySales?.Total ?? 0m) - (todaySales?.Cost ?? 0m),
            TodayInvoicesCount = todaySales?.Count ?? 0,
            CurrentInventoryValue = inventoryValue,
            ExpiredInventoryValue = expiredValue,
            SupplierPayablesTotal = supplierPayables,
            ActiveBranchesCount = branchesCount,
            ActiveMedicinesCount = medicinesCount,
            NearExpiryCount = nearExpiryBatches.Count,
            LowStockCount = lowStockCount,
            SalesTrend = salesTrend,
            CategoryBreakdown = categoryBreakdown,
            RecentInvoices = recentInvoices,
            ExpiryAlerts = expiryAlerts
        });
    }

    [HttpGet("inventory-valuation")]
    [HasPermission(Permissions.ReportsView)]
    public async Task<IActionResult> GetInventoryValuation(CancellationToken ct)
    {
        if (!_tenantContext.HasTenant) return Forbid();
        var tenantId = _tenantContext.TenantId!.Value;

        var items = await _dbContext.Batches.AsNoTracking()
            .Where(b => b.TenantId == tenantId && b.AvailableQuantity > 0 && b.Status == BatchStatus.Active)
            .GroupBy(b => b.MedicineId)
            .Select(g => new
            {
                MedicineId = g.Key,
                TotalQuantity = g.Sum(b => b.AvailableQuantity),
                TotalCostValue = g.Sum(b => b.AvailableQuantity * b.UnitCost),
                TotalRetailValue = g.Sum(b => b.AvailableQuantity * b.SellingPrice)
            })
            .ToListAsync(ct);

        return Ok(new
        {
            Items = items,
            GrandCostValue = items.Sum(i => i.TotalCostValue),
            GrandRetailValue = items.Sum(i => i.TotalRetailValue)
        });
    }
}
