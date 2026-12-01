using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PharmaPlus.Domain.Accounting;
using PharmaPlus.Domain.CashManagement;
using PharmaPlus.Domain.Inventory;
using PharmaPlus.Domain.Purchasing;
using PharmaPlus.Domain.SaaS;
using PharmaPlus.Domain.Sales;

namespace PharmaPlus.Infrastructure.Persistence.Configurations;

public sealed class InventoryConfigurations :
    IEntityTypeConfiguration<Batch>,
    IEntityTypeConfiguration<InventoryTransaction>,
    IEntityTypeConfiguration<StockTransfer>,
    IEntityTypeConfiguration<StockTransferItem>
{
    public void Configure(EntityTypeBuilder<Batch> builder)
    {
        builder.ToTable("Batches", "inv");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.BatchNumber).HasMaxLength(64).IsRequired();
        builder.Property(x => x.ReceivedQuantity).HasPrecision(18, 4);
        builder.Property(x => x.AvailableQuantity).HasPrecision(18, 4);
        builder.Property(x => x.ReservedQuantity).HasPrecision(18, 4);
        builder.Property(x => x.UnitCost).HasPrecision(18, 4);
        builder.Property(x => x.SellingPrice).HasPrecision(18, 4);
        builder.Property(x => x.RowVersion).IsRowVersion();
        builder.HasIndex(x => new { x.TenantId, x.WarehouseId, x.MedicineId, x.Status, x.ExpiryDate });
    }

    public void Configure(EntityTypeBuilder<InventoryTransaction> builder)
    {
        builder.ToTable("InventoryTransactions", "inv");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.QuantityDelta).HasPrecision(18, 4);
        builder.Property(x => x.BalanceAfter).HasPrecision(18, 4);
        builder.Property(x => x.UnitCost).HasPrecision(18, 4);
        builder.Property(x => x.ReferenceType).HasMaxLength(64).IsRequired();
        builder.Property(x => x.Notes).HasMaxLength(500);
        builder.HasIndex(x => new { x.TenantId, x.WarehouseId, x.MedicineId, x.OccurredAtUtc });
    }

    public void Configure(EntityTypeBuilder<StockTransfer> builder)
    {
        builder.ToTable("StockTransfers", "inv");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.TransferNumber).HasMaxLength(64).IsRequired();
        builder.Property(x => x.Notes).HasMaxLength(500);
        builder.Property(x => x.RowVersion).IsRowVersion();
        builder.HasIndex(x => new { x.TenantId, x.TransferNumber }).IsUnique();
    }

    public void Configure(EntityTypeBuilder<StockTransferItem> builder)
    {
        builder.ToTable("StockTransferItems", "inv");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.RequestedQuantity).HasPrecision(18, 4);
        builder.Property(x => x.ReceivedQuantity).HasPrecision(18, 4);
    }
}

public sealed class PurchasingConfigurations :
    IEntityTypeConfiguration<Supplier>,
    IEntityTypeConfiguration<PurchaseOrder>,
    IEntityTypeConfiguration<PurchaseOrderItem>,
    IEntityTypeConfiguration<GoodsReceipt>,
    IEntityTypeConfiguration<GoodsReceiptItem>,
    IEntityTypeConfiguration<SupplierPayment>
{
    public void Configure(EntityTypeBuilder<Supplier> builder)
    {
        builder.ToTable("Suppliers", "pur");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Code).HasMaxLength(32).IsRequired();
        builder.HasIndex(x => new { x.TenantId, x.Code }).IsUnique();
        builder.Property(x => x.NameEn).HasMaxLength(200).IsRequired();
        builder.Property(x => x.NameAr).HasMaxLength(200).IsRequired();
        builder.Property(x => x.CurrentBalance).HasPrecision(18, 4);
        builder.Property(x => x.RowVersion).IsRowVersion();
    }

    public void Configure(EntityTypeBuilder<PurchaseOrder> builder)
    {
        builder.ToTable("PurchaseOrders", "pur");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.OrderNumber).HasMaxLength(64).IsRequired();
        builder.HasIndex(x => new { x.TenantId, x.OrderNumber }).IsUnique();
        builder.Property(x => x.TotalAmount).HasPrecision(18, 4);
        builder.Property(x => x.RowVersion).IsRowVersion();
    }

    public void Configure(EntityTypeBuilder<PurchaseOrderItem> builder)
    {
        builder.ToTable("PurchaseOrderItems", "pur");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.OrderedQuantity).HasPrecision(18, 4);
        builder.Property(x => x.ReceivedQuantity).HasPrecision(18, 4);
        builder.Property(x => x.UnitCost).HasPrecision(18, 4);
    }

    public void Configure(EntityTypeBuilder<GoodsReceipt> builder)
    {
        builder.ToTable("GoodsReceipts", "pur");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.ReceiptNumber).HasMaxLength(64).IsRequired();
        builder.HasIndex(x => new { x.TenantId, x.ReceiptNumber }).IsUnique();
        builder.Property(x => x.TotalCost).HasPrecision(18, 4);
        builder.Property(x => x.RowVersion).IsRowVersion();
    }

    public void Configure(EntityTypeBuilder<GoodsReceiptItem> builder)
    {
        builder.ToTable("GoodsReceiptItems", "pur");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.BatchNumber).HasMaxLength(64).IsRequired();
        builder.Property(x => x.Quantity).HasPrecision(18, 4);
        builder.Property(x => x.UnitCost).HasPrecision(18, 4);
    }

    public void Configure(EntityTypeBuilder<SupplierPayment> builder)
    {
        builder.ToTable("SupplierPayments", "pur");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.PaymentNumber).HasMaxLength(64).IsRequired();
        builder.Property(x => x.Amount).HasPrecision(18, 4);
        builder.Property(x => x.PaymentMethod).HasMaxLength(32).IsRequired();
        builder.Property(x => x.RowVersion).IsRowVersion();
    }
}

public sealed class SalesAndCashConfigurations :
    IEntityTypeConfiguration<Customer>,
    IEntityTypeConfiguration<Sale>,
    IEntityTypeConfiguration<SaleItem>,
    IEntityTypeConfiguration<SaleItemBatch>,
    IEntityTypeConfiguration<SalePayment>,
    IEntityTypeConfiguration<SalesReturn>,
    IEntityTypeConfiguration<SalesReturnItem>,
    IEntityTypeConfiguration<CashRegister>,
    IEntityTypeConfiguration<CashShift>,
    IEntityTypeConfiguration<CashTransaction>,
    IEntityTypeConfiguration<ExpenseCategory>,
    IEntityTypeConfiguration<Expense>
{
    public void Configure(EntityTypeBuilder<Customer> builder)
    {
        builder.ToTable("Customers", "sales");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Name).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Phone).HasMaxLength(32);
        builder.Property(x => x.TotalPurchases).HasPrecision(18, 4);
        builder.Property(x => x.CurrentBalance).HasPrecision(18, 4);
        builder.Property(x => x.RowVersion).IsRowVersion();
    }

    public void Configure(EntityTypeBuilder<Sale> builder)
    {
        builder.ToTable("Sales", "sales");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.InvoiceNumber).HasMaxLength(64).IsRequired();
        builder.HasIndex(x => new { x.TenantId, x.InvoiceNumber }).IsUnique();
        builder.Property(x => x.IdempotencyKey).HasMaxLength(128);
        builder.HasIndex(x => new { x.TenantId, x.IdempotencyKey }).IsUnique().HasFilter("[IdempotencyKey] IS NOT NULL");
        builder.Property(x => x.SubTotal).HasPrecision(18, 4);
        builder.Property(x => x.DiscountTotal).HasPrecision(18, 4);
        builder.Property(x => x.TaxTotal).HasPrecision(18, 4);
        builder.Property(x => x.GrandTotal).HasPrecision(18, 4);
        builder.Property(x => x.TotalCost).HasPrecision(18, 4);
        builder.Property(x => x.PaidTotal).HasPrecision(18, 4);
        builder.Property(x => x.RowVersion).IsRowVersion();
    }

    public void Configure(EntityTypeBuilder<SaleItem> builder)
    {
        builder.ToTable("SaleItems", "sales");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Quantity).HasPrecision(18, 4);
        builder.Property(x => x.ReturnedQuantity).HasPrecision(18, 4);
        builder.Property(x => x.UnitPrice).HasPrecision(18, 4);
        builder.Property(x => x.DiscountAmount).HasPrecision(18, 4);
        builder.Property(x => x.TaxAmount).HasPrecision(18, 4);
        builder.Property(x => x.LineTotal).HasPrecision(18, 4);
        builder.Property(x => x.UnitCost).HasPrecision(18, 4);
        builder.Property(x => x.TotalCost).HasPrecision(18, 4);
    }

    public void Configure(EntityTypeBuilder<SaleItemBatch> builder)
    {
        builder.ToTable("SaleItemBatches", "sales");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Quantity).HasPrecision(18, 4);
        builder.Property(x => x.UnitCost).HasPrecision(18, 4);
    }

    public void Configure(EntityTypeBuilder<SalePayment> builder)
    {
        builder.ToTable("SalePayments", "sales");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Amount).HasPrecision(18, 4);
        builder.Property(x => x.Reference).HasMaxLength(128);
    }

    public void Configure(EntityTypeBuilder<SalesReturn> builder)
    {
        builder.ToTable("SalesReturns", "sales");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.CreditNoteNumber).HasMaxLength(64).IsRequired();
        builder.Property(x => x.TotalRefundAmount).HasPrecision(18, 4);
        builder.Property(x => x.RowVersion).IsRowVersion();
    }

    public void Configure(EntityTypeBuilder<SalesReturnItem> builder)
    {
        builder.ToTable("SalesReturnItems", "sales");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Quantity).HasPrecision(18, 4);
        builder.Property(x => x.RefundAmount).HasPrecision(18, 4);
    }

    public void Configure(EntityTypeBuilder<CashRegister> builder)
    {
        builder.ToTable("CashRegisters", "cash");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Code).HasMaxLength(32).IsRequired();
        builder.Property(x => x.NameEn).HasMaxLength(150).IsRequired();
        builder.Property(x => x.NameAr).HasMaxLength(150).IsRequired();
        builder.Property(x => x.RowVersion).IsRowVersion();
    }

    public void Configure(EntityTypeBuilder<CashShift> builder)
    {
        builder.ToTable("CashShifts", "cash");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.OpeningBalance).HasPrecision(18, 4);
        builder.Property(x => x.ExpectedBalance).HasPrecision(18, 4);
        builder.Property(x => x.ActualClosingBalance).HasPrecision(18, 4);
        builder.Property(x => x.CashDifference).HasPrecision(18, 4);
        builder.Property(x => x.RowVersion).IsRowVersion();
    }

    public void Configure(EntityTypeBuilder<CashTransaction> builder)
    {
        builder.ToTable("CashTransactions", "cash");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Amount).HasPrecision(18, 4);
        builder.Property(x => x.ReferenceType).HasMaxLength(64).IsRequired();
    }

    public void Configure(EntityTypeBuilder<ExpenseCategory> builder)
    {
        builder.ToTable("ExpenseCategories", "cash");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Code).HasMaxLength(32).IsRequired();
        builder.Property(x => x.NameEn).HasMaxLength(150).IsRequired();
        builder.Property(x => x.NameAr).HasMaxLength(150).IsRequired();
        builder.Property(x => x.RowVersion).IsRowVersion();
    }

    public void Configure(EntityTypeBuilder<Expense> builder)
    {
        builder.ToTable("Expenses", "cash");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.ExpenseNumber).HasMaxLength(64).IsRequired();
        builder.Property(x => x.Amount).HasPrecision(18, 4);
        builder.Property(x => x.Description).HasMaxLength(500).IsRequired();
        builder.Property(x => x.RowVersion).IsRowVersion();
    }
}

public sealed class AccountingAndSaasConfigurations :
    IEntityTypeConfiguration<ChartOfAccount>,
    IEntityTypeConfiguration<JournalEntry>,
    IEntityTypeConfiguration<JournalEntryLine>,
    IEntityTypeConfiguration<SubscriptionPlan>,
    IEntityTypeConfiguration<TenantSubscription>,
    IEntityTypeConfiguration<SyncInboxMessage>,
    IEntityTypeConfiguration<IdempotencyRecord>
{
    public void Configure(EntityTypeBuilder<ChartOfAccount> builder)
    {
        builder.ToTable("ChartOfAccounts", "acc");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.AccountCode).HasMaxLength(32).IsRequired();
        builder.HasIndex(x => new { x.TenantId, x.AccountCode }).IsUnique();
        builder.Property(x => x.NameEn).HasMaxLength(200).IsRequired();
        builder.Property(x => x.NameAr).HasMaxLength(200).IsRequired();
        builder.Property(x => x.RowVersion).IsRowVersion();
    }

    public void Configure(EntityTypeBuilder<JournalEntry> builder)
    {
        builder.ToTable("JournalEntries", "acc");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.EntryNumber).HasMaxLength(64).IsRequired();
        builder.HasIndex(x => new { x.TenantId, x.EntryNumber }).IsUnique();
        builder.Property(x => x.Description).HasMaxLength(500).IsRequired();
        builder.Property(x => x.SourceModule).HasMaxLength(64).IsRequired();
        builder.Property(x => x.CurrencyCode).HasMaxLength(3).IsRequired();
        builder.Property(x => x.ExchangeRate).HasPrecision(18, 6);
        builder.Property(x => x.RowVersion).IsRowVersion();
    }

    public void Configure(EntityTypeBuilder<JournalEntryLine> builder)
    {
        builder.ToTable("JournalEntryLines", "acc");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.DebitAmount).HasPrecision(18, 4);
        builder.Property(x => x.CreditAmount).HasPrecision(18, 4);
        builder.Property(x => x.Memo).HasMaxLength(300);

        builder.HasOne(x => x.Account)
            .WithMany()
            .HasForeignKey(x => x.AccountId)
            .OnDelete(DeleteBehavior.Restrict);
    }

    public void Configure(EntityTypeBuilder<SubscriptionPlan> builder)
    {
        builder.ToTable("SubscriptionPlans", "saas");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Code).HasMaxLength(32).IsRequired();
        builder.HasIndex(x => x.Code).IsUnique();
        builder.Property(x => x.NameEn).HasMaxLength(150).IsRequired();
        builder.Property(x => x.NameAr).HasMaxLength(150).IsRequired();
        builder.Property(x => x.MonthlyPrice).HasPrecision(18, 2);
    }

    public void Configure(EntityTypeBuilder<TenantSubscription> builder)
    {
        builder.ToTable("TenantSubscriptions", "saas");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.RowVersion).IsRowVersion();
    }

    public void Configure(EntityTypeBuilder<SyncInboxMessage> builder)
    {
        builder.ToTable("SyncInbox", "sync");
        builder.HasKey(x => x.Id);
        builder.HasIndex(x => x.EventId).IsUnique();
        builder.Property(x => x.DeviceIdentifier).HasMaxLength(128).IsRequired();
        builder.Property(x => x.EventType).HasMaxLength(200).IsRequired();
    }

    public void Configure(EntityTypeBuilder<IdempotencyRecord> builder)
    {
        builder.ToTable("IdempotencyRecords", "sync");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.IdempotencyKey).HasMaxLength(128).IsRequired();
        builder.Property(x => x.Operation).HasMaxLength(64).IsRequired();
        builder.HasIndex(x => new { x.TenantId, x.Operation, x.IdempotencyKey }).IsUnique();
    }
}

