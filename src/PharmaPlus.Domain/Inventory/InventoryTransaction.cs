using PharmaPlus.Domain.Common;

namespace PharmaPlus.Domain.Inventory;

public enum InventoryTransactionType
{
    PurchaseReceipt = 1,
    SaleIssue = 2,
    SaleReturn = 3,
    PurchaseReturn = 4,
    AdjustmentIn = 5,
    AdjustmentOut = 6,
    TransferOut = 7,
    TransferIn = 8,
    DamagedWriteOff = 9,
    ExpiredWriteOff = 10
}

/// <summary>
/// Immutable, auditable inventory movement ledger entry.
/// Stock balances are transactional projections of these movements.
/// </summary>
public sealed class InventoryTransaction : BaseEntity, IBranchScoped
{
    private InventoryTransaction() { } // EF Core

    public InventoryTransaction(
        Guid tenantId,
        Guid branchId,
        Guid warehouseId,
        Guid medicineId,
        Guid batchId,
        InventoryTransactionType transactionType,
        decimal quantityDelta,
        decimal balanceAfter,
        decimal unitCost,
        string referenceType,
        Guid referenceId,
        Guid? performedBy,
        string? notes = null)
    {
        TenantId = tenantId;
        BranchId = branchId;
        WarehouseId = warehouseId;
        MedicineId = medicineId;
        BatchId = batchId;
        TransactionType = transactionType;
        QuantityDelta = quantityDelta;
        BalanceAfter = balanceAfter;
        UnitCost = unitCost;
        ReferenceType = referenceType;
        ReferenceId = referenceId;
        PerformedBy = performedBy;
        Notes = notes?.Trim();
        OccurredAtUtc = DateTimeOffset.UtcNow;
    }

    public Guid TenantId { get; private set; }
    public Guid BranchId { get; private set; }
    public Guid WarehouseId { get; private set; }
    public Guid MedicineId { get; private set; }
    public Guid BatchId { get; private set; }
    public InventoryTransactionType TransactionType { get; private set; }
    public decimal QuantityDelta { get; private set; }
    public decimal BalanceAfter { get; private set; }
    public decimal UnitCost { get; private set; }
    public string ReferenceType { get; private set; } = string.Empty;
    public Guid ReferenceId { get; private set; }
    public Guid? PerformedBy { get; private set; }
    public string? Notes { get; private set; }
    public DateTimeOffset OccurredAtUtc { get; private set; }
}

