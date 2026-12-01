using PharmaPlus.Domain.Common;

namespace PharmaPlus.Domain.Sales;

public sealed class Customer : TenantEntity
{
    private Customer() { }

    public Customer(Guid tenantId, string name, string? phone = null, string? email = null, string? address = null)
    {
        SetTenant(tenantId);
        Name = name.Trim();
        Phone = phone?.Trim();
        Email = email?.Trim();
        Address = address?.Trim();
        IsActive = true;
    }

    public string Name { get; private set; } = string.Empty;
    public string? Phone { get; private set; }
    public string? Email { get; private set; }
    public string? Address { get; private set; }
    public decimal TotalPurchases { get; private set; }
    public decimal CurrentBalance { get; private set; }
    public bool IsActive { get; private set; } = true;

    public void RecordPurchase(decimal amount) => TotalPurchases += amount;
}

public enum SaleStatus
{
    Held = 1,
    Completed = 2,
    PartiallyReturned = 3,
    Returned = 4,
    Cancelled = 5
}

public enum PaymentMethod
{
    Cash = 1,
    Card = 2,
    Electronic = 3,
    Credit = 4
}

public sealed class Sale : BranchEntity
{
    private Sale() { }

    public Sale(
        Guid tenantId,
        Guid branchId,
        Guid warehouseId,
        Guid? cashShiftId,
        Guid? customerId,
        string invoiceNumber,
        string? idempotencyKey,
        SaleStatus status = SaleStatus.Completed)
    {
        SetTenant(tenantId);
        SetBranch(branchId);
        WarehouseId = warehouseId;
        CashShiftId = cashShiftId;
        CustomerId = customerId;
        InvoiceNumber = invoiceNumber.Trim().ToUpperInvariant();
        IdempotencyKey = idempotencyKey?.Trim();
        Status = status;
        SoldAtUtc = DateTimeOffset.UtcNow;
    }

    public Guid WarehouseId { get; private set; }
    public Guid? CashShiftId { get; private set; }
    public Guid? CustomerId { get; private set; }
    public string InvoiceNumber { get; private set; } = string.Empty;
    public string? IdempotencyKey { get; private set; }
    public SaleStatus Status { get; private set; }
    public DateTimeOffset SoldAtUtc { get; private set; }

    public decimal SubTotal { get; private set; }
    public decimal DiscountTotal { get; private set; }
    public decimal TaxTotal { get; private set; }
    public decimal GrandTotal { get; private set; }
    public decimal TotalCost { get; private set; }
    public decimal PaidTotal { get; private set; }

    private readonly List<SaleItem> _items = [];
    public IReadOnlyCollection<SaleItem> Items => _items.AsReadOnly();

    private readonly List<SalePayment> _payments = [];
    public IReadOnlyCollection<SalePayment> Payments => _payments.AsReadOnly();

    public SaleItem AddItem(
        Guid medicineId,
        Guid unitOfMeasureId,
        decimal quantity,
        decimal unitPrice,
        decimal discountAmount,
        decimal taxAmount,
        decimal unitCost)
    {
        var item = new SaleItem(Id, medicineId, unitOfMeasureId, quantity, unitPrice, discountAmount, taxAmount, unitCost);
        _items.Add(item);
        RecalculateTotals();
        return item;
    }

    public void AddPayment(PaymentMethod method, decimal amount, string? reference = null)
    {
        if (amount <= 0) throw new ArgumentOutOfRangeException(nameof(amount));
        _payments.Add(new SalePayment(Id, method, amount, reference));
        PaidTotal = _payments.Sum(p => p.Amount);
    }

    public void MarkReturned(bool fullReturn)
    {
        Status = fullReturn ? SaleStatus.Returned : SaleStatus.PartiallyReturned;
    }

    public void Cancel()
    {
        if (Status != SaleStatus.Held)
            throw new InvalidOperationException("Finalized sales cannot be deleted or cancelled directly; process a return instead.");
        Status = SaleStatus.Cancelled;
    }

    private void RecalculateTotals()
    {
        SubTotal = _items.Sum(i => i.Quantity * i.UnitPrice);
        DiscountTotal = _items.Sum(i => i.DiscountAmount);
        TaxTotal = _items.Sum(i => i.TaxAmount);
        GrandTotal = SubTotal - DiscountTotal + TaxTotal;
        TotalCost = _items.Sum(i => i.TotalCost);
    }
}

public sealed class SaleItem : BaseEntity
{
    private SaleItem() { }

    public SaleItem(
        Guid saleId,
        Guid medicineId,
        Guid unitOfMeasureId,
        decimal quantity,
        decimal unitPrice,
        decimal discountAmount,
        decimal taxAmount,
        decimal unitCost)
    {
        SaleId = saleId;
        MedicineId = medicineId;
        UnitOfMeasureId = unitOfMeasureId;
        Quantity = quantity;
        UnitPrice = unitPrice;
        DiscountAmount = discountAmount;
        TaxAmount = taxAmount;
        UnitCost = unitCost;
        LineTotal = (quantity * unitPrice) - discountAmount + taxAmount;
        TotalCost = quantity * unitCost;
    }

    public Guid SaleId { get; private set; }
    public Guid MedicineId { get; private set; }
    public Guid UnitOfMeasureId { get; private set; }
    public decimal Quantity { get; private set; }
    public decimal ReturnedQuantity { get; private set; }
    public decimal UnitPrice { get; private set; }
    public decimal DiscountAmount { get; private set; }
    public decimal TaxAmount { get; private set; }
    public decimal LineTotal { get; private set; }
    public decimal UnitCost { get; private set; }
    public decimal TotalCost { get; private set; }

    private readonly List<SaleItemBatch> _batchAllocations = [];
    public IReadOnlyCollection<SaleItemBatch> BatchAllocations => _batchAllocations.AsReadOnly();

    public void AddBatchAllocation(Guid batchId, decimal quantity, decimal unitCost)
    {
        _batchAllocations.Add(new SaleItemBatch(Id, batchId, quantity, unitCost));
    }

    public void RecordReturn(decimal qty)
    {
        if (qty <= 0 || ReturnedQuantity + qty > Quantity)
            throw new InvalidOperationException("Returned quantity exceeds eligible remaining quantity.");
        ReturnedQuantity += qty;
    }
}

public sealed class SaleItemBatch : BaseEntity
{
    private SaleItemBatch() { }

    public SaleItemBatch(Guid saleItemId, Guid batchId, decimal quantity, decimal unitCost)
    {
        SaleItemId = saleItemId;
        BatchId = batchId;
        Quantity = quantity;
        UnitCost = unitCost;
    }

    public Guid SaleItemId { get; private set; }
    public Guid BatchId { get; private set; }
    public decimal Quantity { get; private set; }
    public decimal UnitCost { get; private set; }
}

public sealed class SalePayment : BaseEntity
{
    private SalePayment() { }

    public SalePayment(Guid saleId, PaymentMethod method, decimal amount, string? reference)
    {
        SaleId = saleId;
        Method = method;
        Amount = amount;
        Reference = reference?.Trim();
        PaidAtUtc = DateTimeOffset.UtcNow;
    }

    public Guid SaleId { get; private set; }
    public PaymentMethod Method { get; private set; }
    public decimal Amount { get; private set; }
    public string? Reference { get; private set; }
    public DateTimeOffset PaidAtUtc { get; private set; }
}

public enum ReturnDisposition
{
    Resalable = 1,
    Damaged = 2,
    Expired = 3,
    Quarantined = 4
}

public sealed class SalesReturn : BranchEntity
{
    private SalesReturn() { }

    public SalesReturn(Guid tenantId, Guid branchId, Guid originalSaleId, string creditNoteNumber, string reason)
    {
        SetTenant(tenantId);
        SetBranch(branchId);
        OriginalSaleId = originalSaleId;
        CreditNoteNumber = creditNoteNumber.Trim().ToUpperInvariant();
        Reason = reason.Trim();
        ReturnedAtUtc = DateTimeOffset.UtcNow;
    }

    public Guid OriginalSaleId { get; private set; }
    public string CreditNoteNumber { get; private set; } = string.Empty;
    public string Reason { get; private set; } = string.Empty;
    public DateTimeOffset ReturnedAtUtc { get; private set; }
    public decimal TotalRefundAmount { get; private set; }

    private readonly List<SalesReturnItem> _items = [];
    public IReadOnlyCollection<SalesReturnItem> Items => _items.AsReadOnly();

    public void AddItem(Guid saleItemId, Guid medicineId, Guid? batchId, decimal quantity, decimal refundAmount, ReturnDisposition disposition)
    {
        _items.Add(new SalesReturnItem(Id, saleItemId, medicineId, batchId, quantity, refundAmount, disposition));
        TotalRefundAmount = _items.Sum(i => i.RefundAmount);
    }
}

public sealed class SalesReturnItem : BaseEntity
{
    private SalesReturnItem() { }

    public SalesReturnItem(Guid salesReturnId, Guid saleItemId, Guid medicineId, Guid? batchId, decimal quantity, decimal refundAmount, ReturnDisposition disposition)
    {
        SalesReturnId = salesReturnId;
        SaleItemId = saleItemId;
        MedicineId = medicineId;
        BatchId = batchId;
        Quantity = quantity;
        RefundAmount = refundAmount;
        Disposition = disposition;
    }

    public Guid SalesReturnId { get; private set; }
    public Guid SaleItemId { get; private set; }
    public Guid MedicineId { get; private set; }
    public Guid? BatchId { get; private set; }
    public decimal Quantity { get; private set; }
    public decimal RefundAmount { get; private set; }
    public ReturnDisposition Disposition { get; private set; }
}

