using PharmaPlus.Domain.Common;

namespace PharmaPlus.Domain.Inventory;

public enum StockTransferStatus
{
    Requested = 1,
    Approved = 2,
    Shipped = 3,
    Received = 4,
    Completed = 5,
    Cancelled = 6
}

public sealed class StockTransfer : TenantEntity
{
    private StockTransfer() { }

    public StockTransfer(
        Guid tenantId,
        string transferNumber,
        Guid sourceBranchId,
        Guid sourceWarehouseId,
        Guid destinationBranchId,
        Guid destinationWarehouseId,
        string? notes = null)
    {
        SetTenant(tenantId);
        TransferNumber = transferNumber.Trim().ToUpperInvariant();
        SourceBranchId = sourceBranchId;
        SourceWarehouseId = sourceWarehouseId;
        DestinationBranchId = destinationBranchId;
        DestinationWarehouseId = destinationWarehouseId;
        Status = StockTransferStatus.Requested;
        Notes = notes?.Trim();
    }

    public string TransferNumber { get; private set; } = string.Empty;
    public Guid SourceBranchId { get; private set; }
    public Guid SourceWarehouseId { get; private set; }
    public Guid DestinationBranchId { get; private set; }
    public Guid DestinationWarehouseId { get; private set; }
    public StockTransferStatus Status { get; private set; }
    public string? Notes { get; private set; }

    private readonly List<StockTransferItem> _items = [];
    public IReadOnlyCollection<StockTransferItem> Items => _items.AsReadOnly();

    public void AddItem(Guid medicineId, Guid batchId, decimal requestedQuantity)
    {
        if (requestedQuantity <= 0) throw new ArgumentOutOfRangeException(nameof(requestedQuantity));
        _items.Add(new StockTransferItem(Id, medicineId, batchId, requestedQuantity));
    }

    public void Approve() => Status = StockTransferStatus.Approved;
    public void Ship() => Status = StockTransferStatus.Shipped;
    public void Complete() => Status = StockTransferStatus.Completed;
}

public sealed class StockTransferItem : BaseEntity
{
    private StockTransferItem() { }

    public StockTransferItem(Guid stockTransferId, Guid medicineId, Guid batchId, decimal requestedQuantity)
    {
        StockTransferId = stockTransferId;
        MedicineId = medicineId;
        BatchId = batchId;
        RequestedQuantity = requestedQuantity;
    }

    public Guid StockTransferId { get; private set; }
    public Guid MedicineId { get; private set; }
    public Guid BatchId { get; private set; }
    public decimal RequestedQuantity { get; private set; }
    public decimal ReceivedQuantity { get; private set; }

    public void MarkReceived(decimal qty) => ReceivedQuantity = qty;
}

