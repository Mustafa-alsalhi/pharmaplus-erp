using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PharmaPlus.Application.Common.Interfaces;
using PharmaPlus.Application.Common.Models;
using PharmaPlus.Domain.CashManagement;
using PharmaPlus.Domain.Identity;
using PharmaPlus.Domain.Inventory;
using PharmaPlus.Domain.Sales;
using PharmaPlus.Domain.System;
using PharmaPlus.Infrastructure.Accounting;
using PharmaPlus.Infrastructure.Identity;
using PharmaPlus.Infrastructure.Persistence;

namespace PharmaPlus.API.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
public sealed class PosController : ControllerBase
{
    private readonly PharmaPlusDbContext _dbContext;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUserService _currentUserService;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly IAccountingPostingService _accountingService;

    public PosController(
        PharmaPlusDbContext dbContext,
        ITenantContext tenantContext,
        ICurrentUserService currentUserService,
        IDateTimeProvider dateTimeProvider,
        IAccountingPostingService accountingService)
    {
        _dbContext = dbContext;
        _tenantContext = tenantContext;
        _currentUserService = currentUserService;
        _dateTimeProvider = dateTimeProvider;
        _accountingService = accountingService;
    }

    public sealed record CheckoutLineRequest(
        Guid MedicineId,
        Guid UnitOfMeasureId,
        decimal Quantity,
        decimal DiscountAmount = 0,
        decimal TaxAmount = 0);

    public sealed record CheckoutPaymentRequest(PaymentMethod Method, decimal Amount, string? Reference = null);

    public sealed record CheckoutRequest(
        Guid BranchId,
        Guid WarehouseId,
        Guid? CashShiftId,
        Guid? CustomerId,
        string InvoiceNumber,
        string? IdempotencyKey,
        List<CheckoutLineRequest> Items,
        List<CheckoutPaymentRequest> Payments);

    public sealed record ReturnLineRequest(Guid SaleItemId, decimal Quantity, ReturnDisposition Disposition);
    public sealed record ProcessReturnRequest(string CreditNoteNumber, string Reason, List<ReturnLineRequest> Items);

    [HttpGet("context")]
    [HasPermission(Permissions.SalesCreate)]
    public async Task<IActionResult> GetPosContext(CancellationToken ct)
    {
        if (!_tenantContext.HasTenant) return Forbid();
        var tenantId = _tenantContext.TenantId!.Value;

        var branch = _tenantContext.BranchId.HasValue
            ? await _dbContext.Branches.AsNoTracking()
                .FirstOrDefaultAsync(b => b.Id == _tenantContext.BranchId.Value && b.TenantId == tenantId, ct)
            : await _dbContext.Branches.AsNoTracking()
                .Where(b => b.TenantId == tenantId && b.IsActive)
                .OrderByDescending(b => b.IsMainBranch)
                .FirstOrDefaultAsync(ct);

        if (branch is null) return NotFound(new { message = "No active branch found." });

        var warehouse = await _dbContext.Warehouses.AsNoTracking()
            .Where(w => w.TenantId == tenantId && w.BranchId == branch.Id && w.IsActive)
            .OrderByDescending(w => w.IsDefault)
            .FirstOrDefaultAsync(ct);

        if (warehouse is null) return NotFound(new { message = "No active warehouse found for branch." });

        return Ok(new
        {
            BranchId = branch.Id,
            BranchNameAr = branch.NameAr,
            BranchNameEn = branch.NameEn,
            WarehouseId = warehouse.Id,
            WarehouseNameAr = warehouse.NameAr,
            WarehouseNameEn = warehouse.NameEn
        });
    }

    [HttpPost("checkout")]
    [HasPermission(Permissions.SalesCreate)]
    public async Task<IActionResult> Checkout([FromBody] CheckoutRequest request, CancellationToken ct)
    {
        if (!_tenantContext.HasTenant) return Forbid();
        if (request.Items.Count == 0) return BadRequest(new { message = "Cart cannot be empty." });

        var tenantId = _tenantContext.TenantId!.Value;

        // Idempotency check to prevent duplicate POS transactions
        if (!string.IsNullOrWhiteSpace(request.IdempotencyKey))
        {
            var existingSale = await _dbContext.Sales
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.TenantId == tenantId && s.IdempotencyKey == request.IdempotencyKey.Trim(), ct);
            if (existingSale is not null)
            {
                return Ok(new
                {
                    existingSale.Id,
                    existingSale.InvoiceNumber,
                    existingSale.GrandTotal,
                    existingSale.TotalCost,
                    IdempotentReplay = true
                });
            }
        }

        var today = DateOnly.FromDateTime(_dateTimeProvider.UtcNow.UtcDateTime);
        var sale = new Sale(
            tenantId,
            request.BranchId,
            request.WarehouseId,
            request.CashShiftId,
            request.CustomerId,
            request.InvoiceNumber,
            request.IdempotencyKey);

        foreach (var line in request.Items)
        {
            var medicine = await _dbContext.Medicines
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.Id == line.MedicineId && m.TenantId == tenantId, ct);
            if (medicine is null)
                return BadRequest(new { message = $"Medicine {line.MedicineId} not found." });

            // Resolve authoritative server-side price (branch-specific override or default)
            var branchPrice = await _dbContext.ProductPrices
                .AsNoTracking()
                .Where(p => p.TenantId == tenantId &&
                            p.MedicineId == line.MedicineId &&
                            p.UnitOfMeasureId == line.UnitOfMeasureId &&
                            p.BranchId == request.BranchId &&
                            p.IsActive)
                .Select(p => (decimal?)p.SellingPrice)
                .FirstOrDefaultAsync(ct);

            var unitPrice = branchPrice ?? medicine.SellingPrice;

            // Strict FEFO Batch Allocation
            var candidateBatches = await _dbContext.Batches
                .Where(b => b.TenantId == tenantId &&
                            b.BranchId == request.BranchId &&
                            b.WarehouseId == request.WarehouseId &&
                            b.MedicineId == line.MedicineId &&
                            b.Status == BatchStatus.Active &&
                            b.AvailableQuantity > 0)
                .ToListAsync(ct);

            var fefoResult = FefoAllocator.Allocate(candidateBatches, line.Quantity, today);
            if (fefoResult.IsFailure)
                return BadRequest(new { code = fefoResult.ErrorCode, message = fefoResult.ErrorMessage });

            var allocations = fefoResult.Value;
            var totalLineCost = allocations.Sum(a => a.AllocatedQuantity * a.UnitCost);
            var weightedUnitCost = Math.Round(totalLineCost / line.Quantity, 4, MidpointRounding.AwayFromZero);

            var saleItem = sale.AddItem(
                line.MedicineId,
                line.UnitOfMeasureId,
                line.Quantity,
                unitPrice,
                line.DiscountAmount,
                line.TaxAmount,
                weightedUnitCost);

            foreach (var alloc in allocations)
            {
                var batch = candidateBatches.First(b => b.Id == alloc.BatchId);
                batch.Deduct(alloc.AllocatedQuantity);

                saleItem.AddBatchAllocation(batch.Id, alloc.AllocatedQuantity, alloc.UnitCost);

                _dbContext.InventoryTransactions.Add(new InventoryTransaction(
                    tenantId,
                    request.BranchId,
                    request.WarehouseId,
                    line.MedicineId,
                    batch.Id,
                    InventoryTransactionType.SaleIssue,
                    -alloc.AllocatedQuantity,
                    batch.AvailableQuantity,
                    alloc.UnitCost,
                    "Sale",
                    sale.Id,
                    _currentUserService.UserId,
                    $"Invoice {sale.InvoiceNumber} (FEFO)"));
            }
        }

        foreach (var pay in request.Payments)
            sale.AddPayment(pay.Method, pay.Amount, pay.Reference);

        if (sale.PaidTotal < sale.GrandTotal)
            return BadRequest(new { message = $"Paid total ({sale.PaidTotal}) is less than GrandTotal ({sale.GrandTotal})." });

        // Update Cash Shift if linked
        var cashPaid = sale.Payments.Where(p => p.Method == PaymentMethod.Cash).Sum(p => p.Amount);
        var cardOrElecPaid = sale.Payments.Where(p => p.Method is PaymentMethod.Card or PaymentMethod.Electronic).Sum(p => p.Amount);

        if (request.CashShiftId.HasValue)
        {
            var shift = await _dbContext.CashShifts
                .FirstOrDefaultAsync(s => s.Id == request.CashShiftId.Value && s.TenantId == tenantId, ct);
            if (shift is null) return BadRequest(new { message = "Invalid CashShiftId." });

            if (cashPaid > 0)
            {
                shift.ApplyCashMovement(cashPaid);
                _dbContext.CashTransactions.Add(new CashTransaction(
                    tenantId, request.BranchId, shift.Id, CashTransactionType.CashSale,
                    cashPaid, "Sale", sale.Id, _currentUserService.UserId, sale.InvoiceNumber));
            }

            if (cardOrElecPaid > 0)
            {
                _dbContext.CashTransactions.Add(new CashTransaction(
                    tenantId, request.BranchId, shift.Id, CashTransactionType.CardSale,
                    cardOrElecPaid, "Sale", sale.Id, _currentUserService.UserId, sale.InvoiceNumber));
            }
        }

        _dbContext.Sales.Add(sale);

        var netSales = sale.SubTotal - sale.DiscountTotal;
        var journal = await _accountingService.PostSaleAsync(
            tenantId,
            request.BranchId,
            sale.Id,
            sale.InvoiceNumber,
            cashPaid,
            cardOrElecPaid,
            netSales,
            sale.TaxTotal,
            sale.TotalCost,
            ct);

        _dbContext.SyncOutboxMessages.Add(new SyncOutboxMessage(
            tenantId,
            request.BranchId,
            "SaleCompleted.v1",
            JsonSerializer.Serialize(new { sale.Id, sale.InvoiceNumber, sale.GrandTotal, sale.SoldAtUtc })));

        await _dbContext.SaveChangesAsync(ct);

        return Created($"/api/v1/pos/sales/{sale.Id}", new
        {
            sale.Id,
            sale.InvoiceNumber,
            sale.SubTotal,
            sale.DiscountTotal,
            sale.TaxTotal,
            sale.GrandTotal,
            sale.TotalCost,
            JournalEntryId = journal.Id,
            IdempotentReplay = false
        });
    }

    [HttpGet("sales")]
    [HasPermission(Permissions.SalesView)]
    public async Task<IActionResult> GetSales([FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
    {
        if (!_tenantContext.HasTenant) return Forbid();
        var tenantId = _tenantContext.TenantId!.Value;
        pageNumber = Math.Max(1, pageNumber);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = _dbContext.Sales.AsNoTracking().Where(s => s.TenantId == tenantId).OrderByDescending(s => s.SoldAtUtc);
        var total = await query.CountAsync(ct);
        var items = await query.Skip((pageNumber - 1) * pageSize).Take(pageSize)
            .Select(s => new { s.Id, s.InvoiceNumber, s.BranchId, s.Status, s.GrandTotal, s.TotalCost, s.SoldAtUtc })
            .ToListAsync(ct);

        return Ok(new PagedResult<object>(items, total, pageNumber, pageSize));
    }

    [HttpPost("sales/{id:guid}/return")]
    [HasPermission(Permissions.SalesRefund)]
    public async Task<IActionResult> ProcessReturn(Guid id, [FromBody] ProcessReturnRequest request, CancellationToken ct)
    {
        if (!_tenantContext.HasTenant) return Forbid();
        var tenantId = _tenantContext.TenantId!.Value;

        var sale = await _dbContext.Sales
            .Include(s => s.Items)
                .ThenInclude(i => i.BatchAllocations)
            .FirstOrDefaultAsync(s => s.Id == id && s.TenantId == tenantId, ct);

        if (sale is null) return NotFound();

        var salesReturn = new SalesReturn(tenantId, sale.BranchId, sale.Id, request.CreditNoteNumber, request.Reason);
        decimal restockedCost = 0m;

        foreach (var line in request.Items)
        {
            var saleItem = sale.Items.FirstOrDefault(i => i.Id == line.SaleItemId);
            if (saleItem is null)
                return BadRequest(new { message = $"SaleItem {line.SaleItemId} not found on invoice." });

            saleItem.RecordReturn(line.Quantity);

            var unitSellingNet = saleItem.LineTotal / saleItem.Quantity;
            var refundAmount = Math.Round(unitSellingNet * line.Quantity, 4, MidpointRounding.AwayFromZero);

            var primaryBatchAlloc = saleItem.BatchAllocations.FirstOrDefault();
            salesReturn.AddItem(saleItem.Id, saleItem.MedicineId, primaryBatchAlloc?.BatchId, line.Quantity, refundAmount, line.Disposition);

            if (line.Disposition == ReturnDisposition.Resalable && primaryBatchAlloc is not null)
            {
                var batch = await _dbContext.Batches.FirstOrDefaultAsync(b => b.Id == primaryBatchAlloc.BatchId && b.TenantId == tenantId, ct);
                if (batch is not null)
                {
                    batch.Restore(line.Quantity);
                    restockedCost += line.Quantity * batch.UnitCost;

                    _dbContext.InventoryTransactions.Add(new InventoryTransaction(
                        tenantId,
                        sale.BranchId,
                        sale.WarehouseId,
                        saleItem.MedicineId,
                        batch.Id,
                        InventoryTransactionType.SaleReturn,
                        line.Quantity,
                        batch.AvailableQuantity,
                        batch.UnitCost,
                        "SalesReturn",
                        salesReturn.Id,
                        _currentUserService.UserId,
                        $"Return {salesReturn.CreditNoteNumber}"));
                }
            }
        }

        sale.MarkReturned(sale.Items.All(i => i.ReturnedQuantity >= i.Quantity));
        _dbContext.SalesReturns.Add(salesReturn);

        var journal = await _accountingService.PostSalesReturnAsync(
            tenantId,
            sale.BranchId,
            salesReturn.Id,
            salesReturn.CreditNoteNumber,
            salesReturn.TotalRefundAmount,
            restockedCost,
            ct);

        await _dbContext.SaveChangesAsync(ct);

        return Created($"/api/v1/pos/returns/{salesReturn.Id}", new
        {
            salesReturn.Id,
            salesReturn.CreditNoteNumber,
            salesReturn.TotalRefundAmount,
            SaleStatus = sale.Status,
            JournalEntryId = journal.Id
        });
    }
}

