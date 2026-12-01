using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using PharmaPlus.Application.Common.Interfaces;
using PharmaPlus.Domain.Accounting;
using PharmaPlus.Domain.CashManagement;
using PharmaPlus.Domain.Common;
using PharmaPlus.Domain.Inventory;
using PharmaPlus.Domain.Medicines;
using PharmaPlus.Domain.Organizations;
using PharmaPlus.Domain.Purchasing;
using PharmaPlus.Domain.SaaS;
using PharmaPlus.Domain.Sales;
using PharmaPlus.Domain.System;
using PharmaPlus.Infrastructure.Identity;

namespace PharmaPlus.Infrastructure.Persistence;

public sealed class PharmaPlusDbContext
    : IdentityDbContext<ApplicationUser, ApplicationRole, Guid>
{
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUserService _currentUserService;
    private readonly IDateTimeProvider _dateTimeProvider;

    public PharmaPlusDbContext(
        DbContextOptions<PharmaPlusDbContext> options,
        ITenantContext tenantContext,
        ICurrentUserService currentUserService,
        IDateTimeProvider dateTimeProvider)
        : base(options)
    {
        _tenantContext = tenantContext;
        _currentUserService = currentUserService;
        _dateTimeProvider = dateTimeProvider;
    }

    // Organizations
    public DbSet<Tenant> Tenants => Set<Tenant>();
    public DbSet<Branch> Branches => Set<Branch>();
    public DbSet<Warehouse> Warehouses => Set<Warehouse>();
    public DbSet<Device> Devices => Set<Device>();

    // Identity
    public DbSet<Permission> Permissions => Set<Permission>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    // System
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<SyncOutboxMessage> SyncOutboxMessages => Set<SyncOutboxMessage>();

    // Medicines
    public DbSet<MedicineCategory> MedicineCategories => Set<MedicineCategory>();
    public DbSet<Manufacturer> Manufacturers => Set<Manufacturer>();
    public DbSet<UnitOfMeasure> UnitsOfMeasure => Set<UnitOfMeasure>();
    public DbSet<Medicine> Medicines => Set<Medicine>();
    public DbSet<MedicineBarcode> MedicineBarcodes => Set<MedicineBarcode>();
    public DbSet<MedicineUnitConversion> MedicineUnitConversions => Set<MedicineUnitConversion>();
    public DbSet<ProductPrice> ProductPrices => Set<ProductPrice>();
    public DbSet<ProductPriceHistory> ProductPriceHistories => Set<ProductPriceHistory>();

    // Inventory
    public DbSet<Batch> Batches => Set<Batch>();
    public DbSet<InventoryTransaction> InventoryTransactions => Set<InventoryTransaction>();
    public DbSet<StockTransfer> StockTransfers => Set<StockTransfer>();
    public DbSet<StockTransferItem> StockTransferItems => Set<StockTransferItem>();

    // Purchasing
    public DbSet<Supplier> Suppliers => Set<Supplier>();
    public DbSet<PurchaseOrder> PurchaseOrders => Set<PurchaseOrder>();
    public DbSet<PurchaseOrderItem> PurchaseOrderItems => Set<PurchaseOrderItem>();
    public DbSet<GoodsReceipt> GoodsReceipts => Set<GoodsReceipt>();
    public DbSet<GoodsReceiptItem> GoodsReceiptItems => Set<GoodsReceiptItem>();
    public DbSet<SupplierPayment> SupplierPayments => Set<SupplierPayment>();

    // Sales & Returns
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Sale> Sales => Set<Sale>();
    public DbSet<SaleItem> SaleItems => Set<SaleItem>();
    public DbSet<SaleItemBatch> SaleItemBatches => Set<SaleItemBatch>();
    public DbSet<SalePayment> SalePayments => Set<SalePayment>();
    public DbSet<SalesReturn> SalesReturns => Set<SalesReturn>();
    public DbSet<SalesReturnItem> SalesReturnItems => Set<SalesReturnItem>();

    // Cash & Expenses
    public DbSet<CashRegister> CashRegisters => Set<CashRegister>();
    public DbSet<CashShift> CashShifts => Set<CashShift>();
    public DbSet<CashTransaction> CashTransactions => Set<CashTransaction>();
    public DbSet<ExpenseCategory> ExpenseCategories => Set<ExpenseCategory>();
    public DbSet<Expense> Expenses => Set<Expense>();

    // Accounting
    public DbSet<ChartOfAccount> ChartOfAccounts => Set<ChartOfAccount>();
    public DbSet<JournalEntry> JournalEntries => Set<JournalEntry>();
    public DbSet<JournalEntryLine> JournalEntryLines => Set<JournalEntryLine>();

    // SaaS & Sync
    public DbSet<SubscriptionPlan> SubscriptionPlans => Set<SubscriptionPlan>();
    public DbSet<TenantSubscription> TenantSubscriptions => Set<TenantSubscription>();
    public DbSet<SyncInboxMessage> SyncInboxMessages => Set<SyncInboxMessage>();
    public DbSet<IdempotencyRecord> IdempotencyRecords => Set<IdempotencyRecord>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<IdentityUserRole<Guid>>().ToTable("UserRoles", "identity");
        builder.Entity<IdentityUserClaim<Guid>>().ToTable("UserClaims", "identity");
        builder.Entity<IdentityUserLogin<Guid>>().ToTable("UserLogins", "identity");
        builder.Entity<IdentityRoleClaim<Guid>>().ToTable("RoleClaims", "identity");
        builder.Entity<IdentityUserToken<Guid>>().ToTable("UserTokens", "identity");

        builder.ApplyConfigurationsFromAssembly(typeof(PharmaPlusDbContext).Assembly);

        // Global Tenant & Soft-Delete Filters
        builder.Entity<Tenant>().HasQueryFilter(t => !t.IsDeleted);
        ConfigureTenantSoftDeleteFilter<Branch>(builder);
        ConfigureTenantSoftDeleteFilter<Warehouse>(builder);
        ConfigureTenantSoftDeleteFilter<Device>(builder);
        ConfigureTenantSoftDeleteFilter<MedicineCategory>(builder);
        ConfigureTenantSoftDeleteFilter<Manufacturer>(builder);
        ConfigureTenantSoftDeleteFilter<UnitOfMeasure>(builder);
        ConfigureTenantSoftDeleteFilter<Medicine>(builder);
        ConfigureTenantSoftDeleteFilter<MedicineBarcode>(builder);
        ConfigureTenantSoftDeleteFilter<MedicineUnitConversion>(builder);
        ConfigureTenantSoftDeleteFilter<ProductPrice>(builder);
        ConfigureTenantSoftDeleteFilter<Batch>(builder);
        ConfigureTenantSoftDeleteFilter<StockTransfer>(builder);
        ConfigureTenantSoftDeleteFilter<Supplier>(builder);
        ConfigureTenantSoftDeleteFilter<PurchaseOrder>(builder);
        ConfigureTenantSoftDeleteFilter<GoodsReceipt>(builder);
        ConfigureTenantSoftDeleteFilter<SupplierPayment>(builder);
        ConfigureTenantSoftDeleteFilter<Customer>(builder);
        ConfigureTenantSoftDeleteFilter<Sale>(builder);
        ConfigureTenantSoftDeleteFilter<SalesReturn>(builder);
        ConfigureTenantSoftDeleteFilter<CashRegister>(builder);
        ConfigureTenantSoftDeleteFilter<CashShift>(builder);
        ConfigureTenantSoftDeleteFilter<ExpenseCategory>(builder);
        ConfigureTenantSoftDeleteFilter<Expense>(builder);
        ConfigureTenantSoftDeleteFilter<ChartOfAccount>(builder);
        ConfigureTenantSoftDeleteFilter<JournalEntry>(builder);
        ConfigureTenantSoftDeleteFilter<TenantSubscription>(builder);

        builder.Entity<ProductPriceHistory>().HasQueryFilter(x =>
            _tenantContext.IsPlatformAdmin || !_tenantContext.HasTenant || x.TenantId == _tenantContext.TenantId);
        builder.Entity<InventoryTransaction>().HasQueryFilter(x =>
            _tenantContext.IsPlatformAdmin || !_tenantContext.HasTenant || x.TenantId == _tenantContext.TenantId);
        builder.Entity<CashTransaction>().HasQueryFilter(x =>
            _tenantContext.IsPlatformAdmin || !_tenantContext.HasTenant || x.TenantId == _tenantContext.TenantId);
    }

    private void ConfigureTenantSoftDeleteFilter<TEntity>(ModelBuilder builder)
        where TEntity : TenantEntity
    {
        builder.Entity<TEntity>().HasQueryFilter(e =>
            !e.IsDeleted && (_tenantContext.IsPlatformAdmin || !_tenantContext.HasTenant || e.TenantId == _tenantContext.TenantId));
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var now = _dateTimeProvider.UtcNow;
        var userId = _currentUserService.UserId;

        foreach (var entry in ChangeTracker.Entries<AuditableEntity>())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Entity.CreatedAtUtc = now;
                entry.Entity.CreatedBy = userId;
            }
            else if (entry.State == EntityState.Modified)
            {
                entry.Entity.UpdatedAtUtc = now;
                entry.Entity.UpdatedBy = userId;
            }
        }

        return base.SaveChangesAsync(cancellationToken);
    }
}
