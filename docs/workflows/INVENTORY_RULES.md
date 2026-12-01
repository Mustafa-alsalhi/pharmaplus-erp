# PharmaPlus — Inventory & FEFO Rules

1. **Strict FEFO Allocation (`FefoAllocator`)**:
   - Batches are ordered by `ExpiryDate ASC`, then `CreatedAtUtc ASC`.
   - Expired (`ExpiryDate <= today`), `Quarantined`, `Damaged`, and `Depleted` batches are strictly excluded.
   - Multi-batch allocation is performed automatically when a single batch cannot satisfy the requested quantity.
2. **Auditable Movement Ledger**:
   - Every stock change (Goods Receipt, POS Sale, Sales Return, Adjustment, Transfer) appends an immutable `InventoryTransaction` record.
3. **Concurrency Control**:
   - `Batch` carries a SQL Server `RowVersion` optimistic concurrency token to prevent overselling the final unit across concurrent POS terminals.

