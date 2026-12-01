# PharmaPlus — Enterprise Pharmacy ERP, POS & Double-Entry Accounting Platform

<p align="center">
  <strong>Multi-Tenant SaaS &amp; On-Premise Pharmacy Management System</strong><br/>
  Built with <strong>ASP.NET Core 10</strong>, <strong>Angular 21</strong>, <strong>Entity Framework Core 10</strong>, and <strong>SQL Server</strong>
</p>

<p align="center">
  <img src="https://img.shields.io/badge/.NET-10.0-512BD4?style=flat-square&logo=dotnet" alt=".NET 10" />
  <img src="https://img.shields.io/badge/Angular-21-DD0031?style=flat-square&logo=angular" alt="Angular 21" />
  <img src="https://img.shields.io/badge/EF%20Core-10.0-512BD4?style=flat-square" alt="EF Core 10" />
  <img src="https://img.shields.io/badge/SQL%20Server-2022%20%2F%20LocalDB-CC2927?style=flat-square&logo=microsoftsqlserver" alt="SQL Server" />
  <img src="https://img.shields.io/badge/Docker-Compose%20Ready-2496ED?style=flat-square&logo=docker&logoColor=white" alt="Docker" />
  <img src="https://img.shields.io/badge/Architecture-Clean%20%2B%20Modular%20Monolith-0D9488?style=flat-square" alt="Clean Architecture" />
  <img src="https://img.shields.io/badge/Localization-Arabic%20(RTL)%20%26%20English%20(LTR)-10B981?style=flat-square" alt="RTL/LTR" />
</p>

---

## Overview

**PharmaPlus** is a commercial-grade, multi-tenant **Enterprise Pharmacy Management, Point of Sale (POS), Inventory, and Double-Entry Accounting** platform designed for independent pharmacies, multi-branch pharmacies, and large pharmacy chains.

Unlike basic CRUD demos, PharmaPlus enforces real-world financial, pharmaceutical, and concurrency invariants at both the domain and database layers:
- **Zero-trust multi-tenant isolation** derived strictly from validated JWT claims.
- **Strict FEFO (First-Expired, First-Out)** batch allocation that prevents selling expired, quarantined, or damaged stock.
- **Atomic, idempotent POS checkout** that updates batch stock, inventory movement ledgers, cash shifts, and double-entry accounting in a single transaction.
- **Automated double-entry accounting** with balanced, immutable posted journal entries and real-time Trial Balance, Income Statement, and Balance Sheet reconciliation.

---

## Key Engineering Highlights

### 1. Clean Architecture & Modular Monolith
- **Domain (`PharmaPlus.Domain`)**: Zero external dependencies; encapsulates rich domain entities, value invariants, `Result<T>` pattern, `FefoAllocator`, and `JournalEntry` balancing rules.
- **Application (`PharmaPlus.Application`)**: `ITenantContext`, `ICurrentUserService`, `IDateTimeProvider`, FluentValidation, and paginated query contracts.
- **Infrastructure (`PharmaPlus.Infrastructure`)**: EF Core 10 with separate Fluent API configurations, SQL Server schemas (`org`, `identity`, `med`, `inv`, `pur`, `sales`, `cash`, `acc`, `saas`, `sync`, `audit`), ASP.NET Core Identity, JWT + Refresh Token Rotation, and `AccountingPostingService`.
- **API (`PharmaPlus.API`)**: Global exception handling (`ProblemDetails`), policy-based RBAC authorization, Swagger/OpenAPI, and `/health` + `/health/ready` endpoints.

### 2. Security, Multi-Tenancy & RBAC
- **Tenant Isolation**: `TenantId` and `BranchId` are resolved exclusively from signed JWT claims (`ITenantContext`) and enforced via EF Core Global Query Filters and explicit service-level checks.
- **JWT & Refresh Token Rotation**: SHA-256 hashed refresh tokens with **reuse detection** (presenting a revoked token automatically revokes all active user sessions).
- **Granular RBAC**: 19 fine-grained permissions (`medicines.*`, `inventory.*`, `sales.*`, `purchases.*`, `accounting.*`, `users.manage`, `branches.manage`, etc.) mapped across 10 default pharmacy roles.

### 3. Pharmaceutical Inventory & Strict FEFO Engine
- Batch-level tracking (`BatchNumber`, `ExpiryDate`, `UnitCost`, `SellingPrice`, `BatchStatus`, `RowVersion` concurrency token).
- `FefoAllocator` automatically picks the earliest valid non-expired batch, excludes expired/quarantined/damaged stock, and splits allocations across multiple batches when required.
- Immutable `InventoryTransactions` movement ledger for full auditability.

### 4. Keyboard-First POS & Hardware Barcode Support
- Instant barcode lookup (`GET /api/v1/medicines/by-barcode/{barcode}`) with branch-specific pricing override support.
- `autofocus` + `F2` (focus barcode), `F4` (checkout), and `Esc` (clear) for seamless USB HID barcode scanner workflows.
- Idempotent checkout (`IdempotencyKey`) preventing duplicate invoices on network retries.

### 5. Real Double-Entry Accounting
- Automatic posting on **Goods Receipt**, **Supplier Payment**, **POS Sale (Revenue + Tax + COGS)**, **Sales Return (Reversal)**, and **Operating Expenses**.
- Enforces `TotalDebits == TotalCredits` and immutability of posted entries (corrections via `CreateReversal()`).
- Live **Trial Balance**, **Income Statement**, and **Balance Sheet** computed directly from posted ledger lines.

### 6. Modern Angular 21 Frontend (RTL / LTR)
- Standalone components, Angular Signals, functional `authGuard` & `authInterceptor`, and offline-ready SVG vector icons (`AppIconComponent`).
- Executive Manager Dashboard with real-time KPIs, **7-Day Sales & Profit SVG Bar Chart**, **Category Inventory SVG Donut Chart**, and FEFO expiry alert tables.
- Full **Arabic (`RTL`)** and **English (`LTR`)** runtime language switching.

---

## Architecture Diagram

```text
┌─────────────────────────────────────────────────────────────────────────┐
│                    Angular 21 SPA & POS Client (RTL/LTR)                │
│         Standalone Components • Signals • AuthGuard • SVG Charts        │
└───────────────────────────────────┬─────────────────────────────────────┘
                                    │ HTTPS / REST + JWT Bearer
┌───────────────────────────────────▼─────────────────────────────────────┐
│                        PharmaPlus.API (ASP.NET Core 10)                 │
│     Controllers • Policy RBAC • GlobalExceptionMiddleware • Health      │
└───────────────┬───────────────────────────────────────┬─────────────────┘
                │                                       │
┌───────────────▼───────────────┐       ┌───────────────▼─────────────────┐
│    PharmaPlus.Application     │       │    PharmaPlus.Infrastructure    │
│  CQRS Contracts • Validation  │◄──────│  EF Core 10 • Identity • JWT    │
│  ITenantContext • Interfaces  │       │  AccountingPostingService       │
└───────────────┬───────────────┘       └───────────────┬─────────────────┘
                │                                       │
                └───────────────────┬───────────────────┘
                                    ▼
                     ┌─────────────────────────────┐
                     │      PharmaPlus.Domain      │
                     │  Entities • FEFO • Ledger   │
                     └──────────────┬──────────────┘
                                    │
                                    ▼
                     ┌─────────────────────────────┐
                     │    SQL Server / LocalDB     │
                     │  Multi-Schema + Migrations  │
                     └─────────────────────────────┘
```

---

## Solution Structure

```text
PharmaPlus/
├── PharmaPlus.slnx
├── src/
│   ├── PharmaPlus.Domain/          # Core entities, FEFO allocator, double-entry rules
│   ├── PharmaPlus.Application/     # Abstractions, pagination, validation
│   ├── PharmaPlus.Infrastructure/  # EF Core 10, migrations, Identity, JWT, seeder
│   └── PharmaPlus.API/             # REST API, Swagger, health checks
├── frontend/
│   └── pharmaplus-client/          # Angular 21 enterprise UI & POS
├── deployment/
│   ├── docker/                     # Dockerfile.api & docker-compose.yml
│   └── scripts/                    # SQL Server backup & restore scripts
├── docs/                           # Architecture, ERD, inventory/accounting/sync rules
└── tests/
    ├── UnitTests/                  # Domain, FEFO, JWT, accounting unit tests
    ├── ArchitectureTests/          # Clean Architecture dependency enforcement
    └── IntegrationTests/           # Auth, tenant isolation & full E2E ERP lifecycle
```

---

## Getting Started

### Prerequisites
- [.NET 10 SDK](https://dotnet.microsoft.com/) (`10.0.400+`)
- [Node.js](https://nodejs.org/) & Angular CLI 21
- SQL Server / SQL Server LocalDB (`(localdb)\MSSQLLocalDB`) or Docker

### 1. Run the Backend API
```bash
dotnet restore
dotnet ef database update --project src/PharmaPlus.Infrastructure --startup-project src/PharmaPlus.API
dotnet run --project src/PharmaPlus.API
```
- API & Swagger UI: `http://localhost:5172/swagger`
- Health Check: `http://localhost:5172/health`

### 2. Run the Angular 21 Frontend
```bash
cd frontend/pharmaplus-client
npm install
npm start
```
- Open `http://localhost:4200`

### 3. Run with Docker (Cloud / Production Stack)
PharmaPlus ships with containerization and database automation under `deployment/`:
- **`deployment/docker/Dockerfile.api`**: Multi-stage `.NET 10` production build (`sdk:10.0` → `aspnet:10.0` runtime) for a minimal, secure API container.
- **`deployment/docker/docker-compose.yml`**: Orchestrates **SQL Server 2022** (with persistent `pharmaplus_sqldata` volume) alongside **PharmaPlus.API**, wiring connection strings and JWT signing keys via environment variables.
- **`deployment/scripts/backup-db.ps1` & `restore-db.ps1`**: Automated compressed SQL Server `.bak` backups and single-command disaster recovery.

```bash
cd deployment/docker
docker compose up --build
```

### 4. Demo Credentials (Development Mode)
| Role | Email | Password |
|---|---|---|
| Pharmacy Owner | `owner@alshifa.local` | `PharmaPlus@2026!` |
| Pharmacist | `pharmacist@alshifa.local` | `PharmaPlus@2026!` |
| Cashier | `cashier@alshifa.local` | `PharmaPlus@2026!` |
| Accountant | `accountant@alshifa.local` | `PharmaPlus@2026!` |
| Platform Super Admin | `superadmin@pharmaplus.local` | `PharmaPlus@2026!` |

---

## Automated Testing

PharmaPlus includes **Unit Tests**, **Architecture Tests**, and **End-to-End Integration Tests** covering tenant isolation, JWT refresh token reuse detection, FEFO batch splitting, idempotent POS checkout, sales returns, double-entry reconciliation, and offline sync deduplication:

```bash
dotnet test
```

---

## Documentation
- [Implementation Status](IMPLEMENTATION_STATUS.md)
- [Architecture Blueprint & ADRs](docs/architecture/ARCHITECTURE.md)
- [Database Schema & ERD](docs/database/DATABASE.md)
- [Inventory & FEFO Rules](docs/workflows/INVENTORY_RULES.md)
- [Double-Entry Accounting Rules](docs/workflows/ACCOUNTING_RULES.md)
- [Offline-First & Sync Architecture](docs/workflows/OFFLINE_SYNC.md)
- [Deployment & Operations Guide](docs/deployment/DEPLOYMENT.md)
