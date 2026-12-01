# PharmaPlus — Architecture Blueprint

## 1. Architectural Style: Clean Architecture + Modular Monolith

PharmaPlus is structured as a **Modular Monolith** following **Clean Architecture** and **Domain-Driven Design (DDD)** principles.

### Layer Dependencies
```
PharmaPlus.API  ──▶  PharmaPlus.Infrastructure  ──▶  PharmaPlus.Application  ──▶  PharmaPlus.Domain
                                                           ▲
                                                           │
                                                    Modules (Bounded Contexts)
```

- **PharmaPlus.Domain**: Zero external dependencies. Contains base entities (`Entity`, `AuditableEntity`, `TenantEntity`, `BranchEntity`), domain event contracts (`IDomainEvent`), concurrency/guard primitives, and shared value objects.
- **PharmaPlus.Application**: Depends only on `PharmaPlus.Domain`. Defines CQRS contracts, MediatR pipeline behaviors (validation, logging, tenant enforcement), `ITenantContext`, `ICurrentUserService`, `IApplicationDbContext`, `IUnitOfWork`, and pagination models.
- **PharmaPlus.Infrastructure**: Implements persistence (EF Core 10 + SQL Server), ASP.NET Core Identity + JWT + Refresh Token Rotation, EF Core Audit & Tenant/Outbox Interceptors, Background Services, Serilog, and Health Checks.
- **PharmaPlus.API**: Composition root, HTTP endpoints/controllers, global exception middleware, tenant resolution middleware, SignalR hubs, Swagger/OpenAPI, and rate limiting.

## 2. Bounded Contexts (`modules/`)

1. **Organizations**: Tenants, Branches, Warehouses, Devices, Organization Settings, Country/Tax Profiles.
2. **Identity**: Users, Roles, Granular Permissions, Refresh Tokens, User Sessions, Login History.
3. **Medicines**: Catalog, Categories, Manufacturers, Multi-Barcodes, Unit Conversions, Branch Pricing, Price History.
4. **Inventory**: Batches, FEFO Allocation Engine, Stock Movements Ledger, Stock Transfers, Adjustments, Stocktaking, Reservations.
5. **Purchasing**: Suppliers, Purchase Orders, Approvals, Goods Receipts, Purchase Invoices, Supplier Payments, Purchase Returns.
6. **Sales**: Sales Invoices, Sales History, Credit Notes.
7. **PointOfSale**: Keyboard-first POS Session, Cart, Hold/Resume, Split Payments, Thermal Receipt Printing.
8. **Returns**: Sales Returns, Return Inspection (Resalable/Damaged/Expired/Quarantined), Refunds.
9. **CashManagement**: Cash Registers, Shifts, Opening/Closing Balances, Deposits, Withdrawals, Reconciliation.
10. **Accounting**: Chart of Accounts, Double-Entry Journal Entries, General Ledger, Trial Balance, Income Statement, Balance Sheet, Cash Flow, Cost Centers, Fiscal Years & Periods, Expenses.
11. **Customers**: Customer Profiles, Balances, Purchase History.
12. **Suppliers**: Supplier Profiles, Statements, Balances.
13. **Notifications**: SignalR Real-Time Alerts, Email Providers, Low-Stock & Expiry Alerts.
14. **Reporting**: Financial & Operational Reports, PDF/Excel/CSV Export.
15. **Subscriptions**: SaaS Plans, Entitlements, Commercial On-Premise Licensing.
16. **Synchronization**: Transactional Outbox, Sync Inbox, Conflict Detection, Device Registration, Idempotency.

## 3. Offline-First & Hybrid Deployment Topology

```
[Cloud Central Server]  <── Secure HTTPS Sync (Outbox/Inbox) ──>  [Local Branch Server (SQL Server Express)]
                                                                            │
                                                                           LAN
                                                                            │
                                                      [POS Devices / Angular PWA + IndexedDB]
```

- **Stock & Financial Integrity**: Never use Last-Write-Wins for stock movements or financial entries. All stock and accounting mutations are append-only immutable transactions with idempotency keys and sequence numbers.
- **Local Authority**: When disconnected from Cloud Central, each branch operates autonomously against its Local Branch Server using local branch stock as operational authority.

## 4. Architecture Decision Records (ADRs)

### ADR-001: Modular Monolith over Microservices
- **Decision**: Start with a Modular Monolith with strict module boundaries and domain events.
- **Rationale**: Ensures ACID transactions across POS Checkout → FEFO Batch Allocation → Inventory Movement → Cash Movement → Double-Entry Journal Entry without distributed 2PC complexity, while allowing future extraction.

### ADR-002: Strict FEFO Issue Allocation + Configurable Costing
- **Decision**: Enforce FEFO (First-Expired, First-Out) at the physical batch allocation layer, decoupled from accounting valuation (Moving Weighted Average or FIFO).
- **Rationale**: Prevents selling expired or near-expiry medicine while keeping GAAP/IFRS-compliant inventory valuation.

### ADR-003: Multi-Tenant Isolation Strategy
- **Decision**: Derive `TenantId` strictly from authenticated JWT claims / validated server context (`ITenantContext`). Enforce via EF Core Global Query Filters AND explicit service/repository checks. Never trust client-supplied `TenantId`.

