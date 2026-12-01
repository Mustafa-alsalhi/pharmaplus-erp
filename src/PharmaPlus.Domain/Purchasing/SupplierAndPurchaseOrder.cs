using PharmaPlus.Domain.Common;

namespace PharmaPlus.Domain.Purchasing;

public sealed class Supplier : TenantEntity
{
    private Supplier() { }

    public Supplier(Guid tenantId, string code, string nameEn, string nameAr, string? phone = null, string? email = null)
    {
        SetTenant(tenantId);
        Code = code.Trim().ToUpperInvariant();
        NameEn = nameEn.Trim();
        NameAr = nameAr.Trim();
        Phone = phone?.Trim();
        Email = email?.Trim();
        IsActive = true;
    }

    public string Code { get; private set; } = string.Empty;
    public string NameEn { get; private set; } = string.Empty;
    public string NameAr { get; private set; } = string.Empty;
    public string? ContactPerson { get; private set; }
    public string? Phone { get; private set; }
    public string? Email { get; private set; }
    public string? Address { get; private set; }
    public string? TaxNumber { get; private set; }
    public decimal CurrentBalance { get; private set; }
    public bool IsActive { get; private set; } = true;

    public void IncreaseBalance(decimal amount)
    {
        if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
        CurrentBalance += amount;
    }

    public void DecreaseBalance(decimal amount)
    {
        if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
        CurrentBalance -= amount;
    }
}

public enum PurchaseOrderStatus
{
    Draft = 1,
    Submitted = 2,
    Approved = 3,
    PartiallyReceived = 4,
    Received = 5,
    Invoiced = 6,
    Completed = 7,
    Cancelled = 8
}

public sealed class PurchaseOrder : BranchEntity
{
    private PurchaseOrder() { }

    public PurchaseOrder(Guid tenantId, Guid branchId, Guid warehouseId, Guid supplierId, string orderNumber, string? notes = null)
    {
        SetTenant(tenantId);
        SetBranch(branchId);
        WarehouseId = warehouseId;
        SupplierId = supplierId;
        OrderNumber = orderNumber.Trim().ToUpperInvariant();
        Status = PurchaseOrderStatus.Draft;
        OrderDateUtc = DateTimeOffset.UtcNow;
        Notes = notes?.Trim();
    }

    public Guid WarehouseId { get; private set; }
    public Guid SupplierId { get; private set; }
    public string OrderNumber { get; private set; } = string.Empty;
    public PurchaseOrderStatus Status { get; private set; }
    public DateTimeOffset OrderDateUtc { get; private set; }
    public decimal TotalAmount { get; private set; }
    public string? Notes { get; private set; }

    private readonly List<PurchaseOrderItem> _items = [];
    public IReadOnlyCollection<PurchaseOrderItem> Items => _items.AsReadOnly();

    public void AddItem(Guid medicineId, decimal orderedQuantity, decimal unitCost)
    {
        if (Status != PurchaseOrderStatus.Draft)
            throw new InvalidOperationException("Items can only be added to Draft purchase orders.");
        if (orderedQuantity <= 0) throw new ArgumentOutOfRangeException(nameof(orderedQuantity));
        if (unitCost < 0) throw new ArgumentOutOfRangeException(nameof(unitCost));

        _items.Add(new PurchaseOrderItem(Id, medicineId, orderedQuantity, unitCost));
        TotalAmount = _items.Sum(i => i.OrderedQuantity * i.UnitCost);
    }

    public void Submit()
    {
        if (Status != PurchaseOrderStatus.Draft) throw new InvalidOperationException("Only Draft PO can be submitted.");
        if (_items.Count == 0) throw new InvalidOperationException("Cannot submit an empty PO.");
        Status = PurchaseOrderStatus.Submitted;
    }

    public void Approve()
    {
        if (Status is not (PurchaseOrderStatus.Draft or PurchaseOrderStatus.Submitted))
            throw new InvalidOperationException("Only Draft or Submitted PO can be approved.");
        Status = PurchaseOrderStatus.Approved;
    }

    public void UpdateReceivingStatus()
    {
        if (_items.All(i => i.ReceivedQuantity >= i.OrderedQuantity))
            Status = PurchaseOrderStatus.Received;
        else if (_items.Any(i => i.ReceivedQuantity > 0))
            Status = PurchaseOrderStatus.PartiallyReceived;
    }
}

public sealed class PurchaseOrderItem : BaseEntity
{
    private PurchaseOrderItem() { }

    public PurchaseOrderItem(Guid purchaseOrderId, Guid medicineId, decimal orderedQuantity, decimal unitCost)
    {
        PurchaseOrderId = purchaseOrderId;
        MedicineId = medicineId;
        OrderedQuantity = orderedQuantity;
        UnitCost = unitCost;
    }

    public Guid PurchaseOrderId { get; private set; }
    public Guid MedicineId { get; private set; }
    public decimal OrderedQuantity { get; private set; }
    public decimal ReceivedQuantity { get; private set; }
    public decimal UnitCost { get; private set; }

    public void RecordReceived(decimal qty)
    {
        if (qty <= 0) throw new ArgumentOutOfRangeException(nameof(qty));
        ReceivedQuantity += qty;
    }
}

public sealed class GoodsReceipt : BranchEntity
{
    private GoodsReceipt() { }

    public GoodsReceipt(Guid tenantId, Guid branchId, Guid warehouseId, Guid purchaseOrderId, Guid supplierId, string receiptNumber)
    {
        SetTenant(tenantId);
        SetBranch(branchId);
        WarehouseId = warehouseId;
        PurchaseOrderId = purchaseOrderId;
        SupplierId = supplierId;
        ReceiptNumber = receiptNumber.Trim().ToUpperInvariant();
        ReceivedAtUtc = DateTimeOffset.UtcNow;
    }

    public Guid WarehouseId { get; private set; }
    public Guid PurchaseOrderId { get; private set; }
    public Guid SupplierId { get; private set; }
    public string ReceiptNumber { get; private set; } = string.Empty;
    public DateTimeOffset ReceivedAtUtc { get; private set; }
    public decimal TotalCost { get; private set; }

    private readonly List<GoodsReceiptItem> _items = [];
    public IReadOnlyCollection<GoodsReceiptItem> Items => _items.AsReadOnly();

    public void AddItem(Guid medicineId, Guid batchId, string batchNumber, DateOnly expiryDate, decimal quantity, decimal unitCost)
    {
        _items.Add(new GoodsReceiptItem(Id, medicineId, batchId, batchNumber, expiryDate, quantity, unitCost));
        TotalCost = _items.Sum(i => i.Quantity * i.UnitCost);
    }
}

public sealed class GoodsReceiptItem : BaseEntity
{
    private GoodsReceiptItem() { }

    public GoodsReceiptItem(Guid goodsReceiptId, Guid medicineId, Guid batchId, string batchNumber, DateOnly expiryDate, decimal quantity, decimal unitCost)
    {
        GoodsReceiptId = goodsReceiptId;
        MedicineId = medicineId;
        BatchId = batchId;
        BatchNumber = batchNumber;
        ExpiryDate = expiryDate;
        Quantity = quantity;
        UnitCost = unitCost;
    }

    public Guid GoodsReceiptId { get; private set; }
    public Guid MedicineId { get; private set; }
    public Guid BatchId { get; private set; }
    public string BatchNumber { get; private set; } = string.Empty;
    public DateOnly ExpiryDate { get; private set; }
    public decimal Quantity { get; private set; }
    public decimal UnitCost { get; private set; }
}

public sealed class SupplierPayment : BranchEntity
{
    private SupplierPayment() { }

    public SupplierPayment(Guid tenantId, Guid branchId, Guid supplierId, string paymentNumber, decimal amount, string paymentMethod, string? reference = null)
    {
        if (amount <= 0) throw new ArgumentOutOfRangeException(nameof(amount));
        SetTenant(tenantId);
        SetBranch(branchId);
        SupplierId = supplierId;
        PaymentNumber = paymentNumber.Trim().ToUpperInvariant();
        Amount = amount;
        PaymentMethod = paymentMethod;
        Reference = reference?.Trim();
        PaidAtUtc = DateTimeOffset.UtcNow;
    }

    public Guid SupplierId { get; private set; }
    public string PaymentNumber { get; private set; } = string.Empty;
    public decimal Amount { get; private set; }
    public string PaymentMethod { get; private set; } = "Cash";
    public string? Reference { get; private set; }
    public DateTimeOffset PaidAtUtc { get; private set; }
}

