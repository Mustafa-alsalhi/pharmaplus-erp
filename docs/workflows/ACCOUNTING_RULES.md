# PharmaPlus — Double-Entry Accounting Rules

1. **Balanced Journal Entries**:
   - Every posted `JournalEntry` must have `TotalDebits == TotalCredits` and at least 2 lines.
2. **Immutability**:
   - Posted journal entries cannot be edited or deleted. Corrections are made via `CreateReversal()`, which generates a linked reversing entry.
3. **Automated Business Event Postings (`AccountingPostingService`)**:
   - **Goods Receipt**: Debit `1200 Inventory`, Credit `2010 Accounts Payable`.
   - **Supplier Payment**: Debit `2010 Accounts Payable`, Credit `1010 Cash` or `1020 Bank`.
   - **POS Sale**: Debit `1010 Cash` / `1020 Bank`, Credit `4010 Sales Revenue` + `2200 Sales Tax Payable`; AND Debit `5010 COGS`, Credit `1200 Inventory`.
   - **Sales Return**: Debit `4020 Sales Returns`, Credit `1010 Cash`; AND (if resalable) Debit `1200 Inventory`, Credit `5010 COGS`.
   - **Operating Expense**: Debit `5200 Operating Expenses`, Credit `1010 Cash`.
4. **Reconciliation**:
   - Trial Balance, Income Statement, and Balance Sheet are computed directly from posted `JournalEntryLines`.

