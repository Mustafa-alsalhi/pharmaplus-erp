using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PharmaPlus.Application.Common.Interfaces;
using PharmaPlus.Domain.Identity;
using PharmaPlus.Domain.Inventory;
using PharmaPlus.Domain.Purchasing;
using PharmaPlus.Infrastructure.Accounting;
using PharmaPlus.Infrastructure.Identity;
using PharmaPlus.Infrastructure.Persistence;

namespace PharmaPlus.API.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
public sealed class PurchasingController : ControllerBase
{
    private readonly PharmaPlusDbContext _dbContext;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUserService _currentUserService;
    private readonly IAccountingPostingService _accountingService;

    public PurchasingController(
        PharmaPlusDbContext dbContext,
        ITenantContext tenantContext,
        ICurrentUserService currentUserService,
        IAccountingPostingService accountingService)
    {
        _dbContext = dbContext;
        _tenantContext = tenantContext;
        _currentUserService = currentUserService;
        _accountingService = accountingService;
    }

    public sealed record CreateSupplierRequest(string Code, string NameEn, string NameAr, string? Phone = null, string? Email = null);
    public sealed record CreatePoItemRequest(Guid MedicineId, decimal OrderedQuantity, decimal UnitCost);
    public sealed record CreatePoRequest(Guid BranchId, Guid WarehouseId, Guid SupplierId, string OrderNumber, List<CreatePoItemRequest> Items, string? Notes = null);
    public sealed record ReceiveItemRequest(Guid MedicineId, string BatchNumber, DateOnly ExpiryDate, decimal Quantity, decimal UnitCost, decimal SellingPrice);
    public sealed record ReceivePoRequest(string ReceiptNumber, List<ReceiveItemRequest> Items);
    public sealed record SupplierPaymentRequest(Guid BranchId, Guid SupplierId, string PaymentNumber, decimal Amount, string PaymentMethod = "Cash", string? Reference = null);

    [HttpGet("suppliers")]
    [HasPermission(Permissions.PurchasesCreate)]
    public async Task<IActionResult> GetSuppliers(CancellationToken ct)
    {
        if (!_tenantContext.HasTenant) return Forbid();
        var tenantId = _tenantContext.TenantId!.Value;

        var items = await _dbContext.Suppliers.AsNoTracking()
            .Where(s => s.TenantId == tenantId)
            .OrderBy(s => s.NameEn)
            .Select(s => new { s.Id, s.Code, s.NameEn, s.NameAr, s.Phone, s.CurrentBalance, s.IsActive })
            .ToListAsync(ct);

        return Ok(items);
    }

    [HttpPost("suppliers")]
    [HasPermission(Permissions.PurchasesCreate)]
    public async Task<IActionResult> CreateSupplier([FromBody] CreateSupplierRequest request, CancellationToken ct)
    {
        if (!_tenantContext.HasTenant) return Forbid();
        var tenantId = _tenantContext.TenantId!.Value;
        var code = request.Code.Trim().ToUpperInvariant();

        if (await _dbContext.Suppliers.AnyAsync(s => s.TenantId == tenantId && s.Code == code, ct))
            return Conflict(new { message = $"Supplier code '{code}' already exists." });

        var supplier = new Supplier(tenantId, code, request.NameEn, request.NameAr, request.Phone, request.Email);
        _dbContext.Suppliers.Add(supplier);
        await _dbContext.SaveChangesAsync(ct);

        return Created($"/api/v1/purchasing/suppliers/{supplier.Id}", new { supplier.Id, supplier.Code, supplier.NameEn, supplier.NameAr });
    }

    [HttpPost("orders")]
    [HasPermission(Permissions.PurchasesCreate)]
    public async Task<IActionResult> CreatePurchaseOrder([FromBody] CreatePoRequest request, CancellationToken ct)
    {
        if (!_tenantContext.HasTenant) return Forbid();
        var tenantId = _tenantContext.TenantId!.Value;

        var po = new PurchaseOrder(tenantId, request.BranchId, request.WarehouseId, request.SupplierId, request.OrderNumber, request.Notes);
        foreach (var item in request.Items)
            po.AddItem(item.MedicineId, item.OrderedQuantity, item.UnitCost);

        po.Submit();
        _dbContext.PurchaseOrders.Add(po);
        await _dbContext.SaveChangesAsync(ct);

        return Created($"/api/v1/purchasing/orders/{po.Id}", new { po.Id, po.OrderNumber, po.Status, po.TotalAmount });
    }

    [HttpPost("orders/{id:guid}/approve")]
    [HasPermission(Permissions.PurchasesApprove)]
    public async Task<IActionResult> ApprovePurchaseOrder(Guid id, CancellationToken ct)
    {
        if (!_tenantContext.HasTenant) return Forbid();
        var tenantId = _tenantContext.TenantId!.Value;

        var po = await _dbContext.PurchaseOrders.FirstOrDefaultAsync(p => p.Id == id && p.TenantId == tenantId, ct);
        if (po is null) return NotFound();

        po.Approve();
        await _dbContext.SaveChangesAsync(ct);
        return Ok(new { po.Id, po.Status });
    }

    [HttpPost("orders/{id:guid}/receive")]
    [HasPermission(Permissions.PurchasesCreate)]
    public async Task<IActionResult> ReceiveGoods(Guid id, [FromBody] ReceivePoRequest request, CancellationToken ct)
    {
        if (!_tenantContext.HasTenant) return Forbid();
        var tenantId = _tenantContext.TenantId!.Value;

        var po = await _dbContext.PurchaseOrders
            .Include(p => p.Items)
            .FirstOrDefaultAsync(p => p.Id == id && p.TenantId == tenantId, ct);
        if (po is null) return NotFound();

        if (po.Status is not (PurchaseOrderStatus.Approved or PurchaseOrderStatus.PartiallyReceived))
            return BadRequest(new { message = "Purchase order must be Approved before receiving goods." });

        var supplier = await _dbContext.Suppliers.FirstOrDefaultAsync(s => s.Id == po.SupplierId && s.TenantId == tenantId, ct);
        if (supplier is null) return BadRequest(new { message = "Supplier not found." });

        var receipt = new GoodsReceipt(tenantId, po.BranchId, po.WarehouseId, po.Id, po.SupplierId, request.ReceiptNumber);

        foreach (var line in request.Items)
        {
            var poItem = po.Items.FirstOrDefault(i => i.MedicineId == line.MedicineId);
            if (poItem is null)
                return BadRequest(new { message = $"Medicine {line.MedicineId} is not part of PO {po.OrderNumber}." });

            poItem.RecordReceived(line.Quantity);

            var batch = new Batch(
                tenantId,
                po.BranchId,
                po.WarehouseId,
                line.MedicineId,
                line.BatchNumber,
                line.ExpiryDate,
                line.Quantity,
                line.UnitCost,
                line.SellingPrice,
                po.SupplierId);

            _dbContext.Batches.Add(batch);
            receipt.AddItem(line.MedicineId, batch.Id, batch.BatchNumber, batch.ExpiryDate, line.Quantity, line.UnitCost);

            _dbContext.InventoryTransactions.Add(new InventoryTransaction(
                tenantId,
                po.BranchId,
                po.WarehouseId,
                line.MedicineId,
                batch.Id,
                InventoryTransactionType.PurchaseReceipt,
                line.Quantity,
                batch.AvailableQuantity,
                line.UnitCost,
                "GoodsReceipt",
                receipt.Id,
                _currentUserService.UserId,
                $"PO {po.OrderNumber}"));
        }

        po.UpdateReceivingStatus();
        supplier.IncreaseBalance(receipt.TotalCost);
        _dbContext.GoodsReceipts.Add(receipt);

        var journal = await _accountingService.PostPurchaseReceiptAsync(
            tenantId, po.BranchId, receipt.Id, receipt.ReceiptNumber, receipt.TotalCost, ct);

        await _dbContext.SaveChangesAsync(ct);

        return Created($"/api/v1/purchasing/receipts/{receipt.Id}", new
        {
            receipt.Id,
            receipt.ReceiptNumber,
            receipt.TotalCost,
            PoStatus = po.Status,
            JournalEntryId = journal.Id
        });
    }

    [HttpPost("payments")]
    [HasPermission(Permissions.PurchasesApprove)]
    public async Task<IActionResult> PaySupplier([FromBody] SupplierPaymentRequest request, CancellationToken ct)
    {
        if (!_tenantContext.HasTenant) return Forbid();
        var tenantId = _tenantContext.TenantId!.Value;

        var supplier = await _dbContext.Suppliers.FirstOrDefaultAsync(s => s.Id == request.SupplierId && s.TenantId == tenantId, ct);
        if (supplier is null) return NotFound();

        var payment = new SupplierPayment(tenantId, request.BranchId, supplier.Id, request.PaymentNumber, request.Amount, request.PaymentMethod, request.Reference);
        supplier.DecreaseBalance(request.Amount);
        _dbContext.SupplierPayments.Add(payment);

        var isBank = !string.Equals(request.PaymentMethod, "Cash", StringComparison.OrdinalIgnoreCase);
        var journal = await _accountingService.PostSupplierPaymentAsync(
            tenantId, request.BranchId, payment.Id, payment.PaymentNumber, request.Amount, isBank, ct);

        await _dbContext.SaveChangesAsync(ct);

        return Ok(new { payment.Id, payment.PaymentNumber, supplier.CurrentBalance, JournalEntryId = journal.Id });
    }
}

