# PharmaPlus — Offline-First & Synchronization Architecture

1. **Topology**:
   - Cloud Central Server <-> Secure HTTPS Sync (`SyncOutbox` / `SyncInbox`) <-> Local Branch Server (SQL Server Express) <-> LAN POS Terminals (Angular PWA + IndexedDB).
2. **Idempotency & Deduplication**:
   - POS checkouts carry an `IdempotencyKey` (`IX_Sales_TenantId_IdempotencyKey`) to prevent duplicate invoices on network retries.
   - Offline events pushed to `/api/v1/sync/push` carry a unique `EventId` and `SequenceNumber`, deduplicated via `SyncInbox`.
3. **Financial & Stock Integrity**:
   - Stock movements and financial journal entries are append-only immutable transactions (no Last-Write-Wins overwrites).
   - While disconnected from Cloud Central, each branch uses its Local Branch Server stock as operational authority.

