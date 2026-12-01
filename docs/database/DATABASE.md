# PharmaPlus — Database Schema & ERD

## 1. Core Design Principles

- **Database Engine**: SQL Server (with SQL Server Express support for local branch servers).
- **Precision**: `decimal(18, 4)` for quantities and unit costs; `decimal(18, 2)` for monetary totals; `decimal(18, 6)` for exchange rates.
- **Timestamps**: All server-persisted audit timestamps use `datetimeoffset` / UTC (`CreatedAtUtc`, `UpdatedAtUtc`), with offline transaction local timestamp + timezone preserved where applicable.
- **Concurrency**: `RowVersion` (`byte[]` / `rowversion`) on critical stock, batch, cash shift, and financial entities.
- **Soft Delete**: `IsDeleted`, `DeletedAtUtc`, `DeletedBy` on master entities; **forbidden** on posted financial journal entries and inventory movement ledgers (append-only).

## 2. Phase 2 Initial Core ERD (Organization, Identity, System)

```mermaid
erDiagram
    Tenants ||--o{ Branches : owns
    Tenants ||--o{ ApplicationUsers : has
    Tenants ||--o{ ApplicationRoles : defines
    Branches ||--o{ Warehouses : contains
    Branches ||--o{ Devices : registers
    ApplicationUsers ||--o{ RefreshTokens : holds
    ApplicationUsers }o--o{ ApplicationRoles : assigned
    ApplicationRoles ||--o{ RolePermissions : grants
    Permissions ||--o{ RolePermissions : mapped_to

    Tenants {
        uniqueidentifier Id PK
        nvarchar Code UK
        nvarchar NameEn
        nvarchar NameAr
        nvarchar DefaultCurrencyCode
        nvarchar CountryCode
        bit IsActive
        datetimeoffset CreatedAtUtc
    }

    Branches {
        uniqueidentifier Id PK
        uniqueidentifier TenantId FK
        nvarchar Code
        nvarchar NameEn
        nvarchar NameAr
        bit IsMainBranch
        bit IsActive
    }

    Warehouses {
        uniqueidentifier Id PK
        uniqueidentifier TenantId FK
        uniqueidentifier BranchId FK
        nvarchar Code
        nvarchar NameEn
        nvarchar NameAr
        bit IsDefault
        bit IsActive
    }

    Devices {
        uniqueidentifier Id PK
        uniqueidentifier TenantId FK
        uniqueidentifier BranchId FK
        nvarchar DeviceIdentifier UK
        nvarchar Name
        int DeviceType
        bit IsTrusted
        bit IsActive
    }
```

## 3. Planned Schema Groups (Phases 3–12)

- **Organization**: `Tenants`, `Branches`, `Warehouses`, `Devices`, `OrganizationSettings`
- **Identity**: `Users`, `Roles`, `Permissions`, `UserRoles`, `RolePermissions`, `RefreshTokens`, `UserSessions`
- **Products**: `Medicines`, `MedicineCategories`, `Manufacturers`, `MedicineBarcodes`, `UnitsOfMeasure`, `MedicineUnitConversions`, `ProductPrices`
- **Inventory**: `Batches`, `InventoryBalances`, `InventoryTransactions`, `StockTransfers`, `StockTransferItems`, `StockAdjustments`, `StockAdjustmentItems`, `StockReservations`
- **Purchasing**: `Suppliers`, `PurchaseOrders`, `PurchaseOrderItems`, `GoodsReceipts`, `GoodsReceiptItems`, `PurchaseInvoices`, `PurchaseInvoiceItems`, `PurchasePayments`, `PurchaseReturns`, `PurchaseReturnItems`
- **Sales**: `Customers`, `Sales`, `SaleItems`, `SaleItemBatches`, `SalePayments`, `SalesReturns`, `SalesReturnItems`, `ReturnInspections`
- **Cash**: `CashRegisters`, `CashShifts`, `CashTransactions`, `CashDeposits`, `CashWithdrawals`
- **Accounting**: `ChartOfAccounts`, `AccountingPeriods`, `FiscalYears`, `JournalEntries`, `JournalEntryLines`, `CostCenters`, `BankAccounts`, `BankTransactions`, `Expenses`, `ExpenseCategories`
- **System & Sync**: `AuditLogs`, `Notifications`, `Attachments`, `ApplicationSettings`, `DeviceRegistrations`, `SyncEvents`, `SyncOutbox`, `SyncInbox`, `SyncConflicts`, `IdempotencyRecords`
- **SaaS**: `SubscriptionPlans`, `Subscriptions`, `SubscriptionFeatures`, `SubscriptionInvoices`, `CommercialLicenses`

