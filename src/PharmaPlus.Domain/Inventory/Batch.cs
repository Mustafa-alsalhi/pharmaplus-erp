using PharmaPlus.Domain.Common;

namespace PharmaPlus.Domain.Inventory;

public enum BatchStatus
{
    Active = 1,
    Quarantined = 2,
    Damaged = 3,
    Expired = 4,
    Depleted = 5
}

/// <summary>
/// Represents a physical medicine batch/lot in a specific warehouse with expiry and cost tracking.
/// </summary>
public sealed class Batch : BranchEntity
{
    private Batch() { } // EF Core

    public Batch(
        Guid tenantId,
        Guid branchId,
        Guid warehouseId,
        Guid medicineId,
        string batchNumber,
        DateOnly expiryDate,
        decimal receivedQuantity,
        decimal unitCost,
        decimal sellingPrice,
        Guid? supplierId = null,
        DateOnly? productionDate = null)
    {
        if (receivedQuantity <= 0) throw new ArgumentOutOfRangeException(nameof(receivedQuantity));
        if (unitCost < 0) throw new ArgumentOutOfRangeException(nameof(unitCost));
        if (sellingPrice < 0) throw new ArgumentOutOfRangeException(nameof(sellingPrice));

        SetTenant(tenantId);
        SetBranch(branchId);
        WarehouseId = warehouseId;
        MedicineId = medicineId;
        SupplierId = supplierId;
        BatchNumber = batchNumber.Trim().ToUpperInvariant();
        ProductionDate = productionDate;
        ExpiryDate = expiryDate;
        ReceivedQuantity = receivedQuantity;
        AvailableQuantity = receivedQuantity;
        UnitCost = unitCost;
        SellingPrice = sellingPrice;
        Status = BatchStatus.Active;
    }

    public Guid WarehouseId { get; private set; }
    public Guid MedicineId { get; private set; }
    public Guid? SupplierId { get; private set; }
    public string BatchNumber { get; private set; } = string.Empty;
    public DateOnly? ProductionDate { get; private set; }
    public DateOnly ExpiryDate { get; private set; }
    public decimal ReceivedQuantity { get; private set; }
    public decimal AvailableQuantity { get; private set; }
    public decimal ReservedQuantity { get; private set; }
    public decimal UnitCost { get; private set; }
    public decimal SellingPrice { get; private set; }
    public BatchStatus Status { get; private set; } = BatchStatus.Active;

    public decimal UnreservedAvailable => Math.Max(0, AvailableQuantity - ReservedQuantity);

    public bool IsEligibleForFefo(DateOnly asOfDate) =>
        Status == BatchStatus.Active &&
        ExpiryDate > asOfDate &&
        UnreservedAvailable > 0;

    public void Deduct(decimal quantity)
    {
        if (quantity <= 0) throw new ArgumentOutOfRangeException(nameof(quantity));
        if (quantity > AvailableQuantity)
            throw new InvalidOperationException($"Insufficient batch quantity. Available={AvailableQuantity}, Requested={quantity}");

        AvailableQuantity -= quantity;
        if (AvailableQuantity == 0 && Status == BatchStatus.Active)
            Status = BatchStatus.Depleted;
    }

    public void Restore(decimal quantity)
    {
        if (quantity <= 0) throw new ArgumentOutOfRangeException(nameof(quantity));
        AvailableQuantity += quantity;
        if (Status == BatchStatus.Depleted && AvailableQuantity > 0)
            Status = BatchStatus.Active;
    }

    public void Quarantine() => Status = BatchStatus.Quarantined;
    public void MarkDamaged() => Status = BatchStatus.Damaged;
    public void MarkExpired() => Status = BatchStatus.Expired;
}

