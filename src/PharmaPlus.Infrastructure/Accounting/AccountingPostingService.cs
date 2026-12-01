using Microsoft.EntityFrameworkCore;
using PharmaPlus.Application.Common.Interfaces;
using PharmaPlus.Domain.Accounting;
using PharmaPlus.Infrastructure.Persistence;

namespace PharmaPlus.Infrastructure.Accounting;

public static class StandardAccountCodes
{
    public const string CashOnHand = "1010";
    public const string BankAndCards = "1020";
    public const string Inventory = "1200";
    public const string AccountsPayable = "2010";
    public const string SalesTaxPayable = "2200";
    public const string SalesRevenue = "4010";
    public const string SalesReturns = "4020";
    public const string CostOfGoodsSold = "5010";
    public const string OperatingExpenses = "5200";
}

public interface IAccountingPostingService
{
    Task<Dictionary<string, Guid>> EnsureStandardChartOfAccountsAsync(Guid tenantId, CancellationToken ct);
    Task<JournalEntry> PostPurchaseReceiptAsync(Guid tenantId, Guid branchId, Guid receiptId, string receiptNumber, decimal totalCost, CancellationToken ct);
    Task<JournalEntry> PostSupplierPaymentAsync(Guid tenantId, Guid branchId, Guid paymentId, string paymentNumber, decimal amount, bool isBank, CancellationToken ct);
    Task<JournalEntry> PostSaleAsync(Guid tenantId, Guid branchId, Guid saleId, string invoiceNumber, decimal cashAmount, decimal cardAmount, decimal netSales, decimal taxAmount, decimal totalCost, CancellationToken ct);
    Task<JournalEntry> PostSalesReturnAsync(Guid tenantId, Guid branchId, Guid returnId, string creditNoteNumber, decimal refundAmount, decimal restockedCost, CancellationToken ct);
    Task<JournalEntry> PostExpenseAsync(Guid tenantId, Guid branchId, Guid expenseId, string expenseNumber, decimal amount, string description, CancellationToken ct);
}

public sealed class AccountingPostingService : IAccountingPostingService
{
    private readonly PharmaPlusDbContext _dbContext;
    private readonly ICurrentUserService _currentUserService;
    private readonly IDateTimeProvider _dateTimeProvider;

    public AccountingPostingService(
        PharmaPlusDbContext dbContext,
        ICurrentUserService currentUserService,
        IDateTimeProvider dateTimeProvider)
    {
        _dbContext = dbContext;
        _currentUserService = currentUserService;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<Dictionary<string, Guid>> EnsureStandardChartOfAccountsAsync(Guid tenantId, CancellationToken ct)
    {
        var existing = await _dbContext.ChartOfAccounts
            .Where(a => a.TenantId == tenantId)
            .ToDictionaryAsync(a => a.AccountCode, a => a.Id, ct);

        var defaults = new (string Code, string NameEn, string NameAr, AccountType Type)[]
        {
            (StandardAccountCodes.CashOnHand, "Cash on Hand", "الصندوق النقدي", AccountType.Asset),
            (StandardAccountCodes.BankAndCards, "Bank & Card Receivables", "البنك والشبكة", AccountType.Asset),
            (StandardAccountCodes.Inventory, "Pharmacy Inventory", "مخزون الأدوية", AccountType.Asset),
            (StandardAccountCodes.AccountsPayable, "Accounts Payable - Suppliers", "ذمم الموردين الدائنة", AccountType.Liability),
            (StandardAccountCodes.SalesTaxPayable, "Sales Tax Payable", "ضريبة المبيعات المستحقة", AccountType.Liability),
            (StandardAccountCodes.SalesRevenue, "Sales Revenue", "إيرادات المبيعات", AccountType.Revenue),
            (StandardAccountCodes.SalesReturns, "Sales Returns & Allowances", "مردودات المبيعات", AccountType.Revenue),
            (StandardAccountCodes.CostOfGoodsSold, "Cost of Goods Sold (COGS)", "تكلفة البضاعة المباعة", AccountType.Expense),
            (StandardAccountCodes.OperatingExpenses, "Operating Expenses", "المصروفات التشغيلية", AccountType.Expense)
        };

        bool added = false;
        foreach (var (code, nameEn, nameAr, type) in defaults)
        {
            if (!existing.ContainsKey(code))
            {
                var acc = new ChartOfAccount(tenantId, code, nameEn, nameAr, type);
                _dbContext.ChartOfAccounts.Add(acc);
                existing[code] = acc.Id;
                added = true;
            }
        }

        if (added)
            await _dbContext.SaveChangesAsync(ct);

        return existing;
    }

    public async Task<JournalEntry> PostPurchaseReceiptAsync(Guid tenantId, Guid branchId, Guid receiptId, string receiptNumber, decimal totalCost, CancellationToken ct)
    {
        var accounts = await EnsureStandardChartOfAccountsAsync(tenantId, ct);
        var entry = CreateEntry(tenantId, branchId, $"JE-GRN-{receiptNumber}", $"Goods Receipt {receiptNumber}", "Purchasing", receiptId);

        entry.AddLine(accounts[StandardAccountCodes.Inventory], totalCost, 0, "Inventory received");
        entry.AddLine(accounts[StandardAccountCodes.AccountsPayable], 0, totalCost, "Supplier liability");

        return FinalizeAndAdd(entry);
    }

    public async Task<JournalEntry> PostSupplierPaymentAsync(Guid tenantId, Guid branchId, Guid paymentId, string paymentNumber, decimal amount, bool isBank, CancellationToken ct)
    {
        var accounts = await EnsureStandardChartOfAccountsAsync(tenantId, ct);
        var entry = CreateEntry(tenantId, branchId, $"JE-PAY-{paymentNumber}", $"Supplier Payment {paymentNumber}", "Purchasing", paymentId);

        var creditAccount = isBank ? accounts[StandardAccountCodes.BankAndCards] : accounts[StandardAccountCodes.CashOnHand];
        entry.AddLine(accounts[StandardAccountCodes.AccountsPayable], amount, 0, "Reduce supplier payable");
        entry.AddLine(creditAccount, 0, amount, "Payment outflow");

        return FinalizeAndAdd(entry);
    }

    public async Task<JournalEntry> PostSaleAsync(
        Guid tenantId,
        Guid branchId,
        Guid saleId,
        string invoiceNumber,
        decimal cashAmount,
        decimal cardAmount,
        decimal netSales,
        decimal taxAmount,
        decimal totalCost,
        CancellationToken ct)
    {
        var accounts = await EnsureStandardChartOfAccountsAsync(tenantId, ct);
        var entry = CreateEntry(tenantId, branchId, $"JE-SALE-{invoiceNumber}", $"POS Sale {invoiceNumber}", "Sales", saleId);

        if (cashAmount > 0)
            entry.AddLine(accounts[StandardAccountCodes.CashOnHand], cashAmount, 0, "Cash received");
        if (cardAmount > 0)
            entry.AddLine(accounts[StandardAccountCodes.BankAndCards], cardAmount, 0, "Card/Electronic received");

        if (netSales > 0)
            entry.AddLine(accounts[StandardAccountCodes.SalesRevenue], 0, netSales, "Sales revenue");
        if (taxAmount > 0)
            entry.AddLine(accounts[StandardAccountCodes.SalesTaxPayable], 0, taxAmount, "Sales tax");

        if (totalCost > 0)
        {
            entry.AddLine(accounts[StandardAccountCodes.CostOfGoodsSold], totalCost, 0, "COGS");
            entry.AddLine(accounts[StandardAccountCodes.Inventory], 0, totalCost, "Inventory issued (FEFO)");
        }

        return FinalizeAndAdd(entry);
    }

    public async Task<JournalEntry> PostSalesReturnAsync(
        Guid tenantId,
        Guid branchId,
        Guid returnId,
        string creditNoteNumber,
        decimal refundAmount,
        decimal restockedCost,
        CancellationToken ct)
    {
        var accounts = await EnsureStandardChartOfAccountsAsync(tenantId, ct);
        var entry = CreateEntry(tenantId, branchId, $"JE-RET-{creditNoteNumber}", $"Sales Return {creditNoteNumber}", "Returns", returnId);

        entry.AddLine(accounts[StandardAccountCodes.SalesReturns], refundAmount, 0, "Sales return");
        entry.AddLine(accounts[StandardAccountCodes.CashOnHand], 0, refundAmount, "Cash refunded");

        if (restockedCost > 0)
        {
            entry.AddLine(accounts[StandardAccountCodes.Inventory], restockedCost, 0, "Resalable stock returned");
            entry.AddLine(accounts[StandardAccountCodes.CostOfGoodsSold], 0, restockedCost, "COGS reversal");
        }

        return FinalizeAndAdd(entry);
    }

    public async Task<JournalEntry> PostExpenseAsync(Guid tenantId, Guid branchId, Guid expenseId, string expenseNumber, decimal amount, string description, CancellationToken ct)
    {
        var accounts = await EnsureStandardChartOfAccountsAsync(tenantId, ct);
        var entry = CreateEntry(tenantId, branchId, $"JE-EXP-{expenseNumber}", $"Expense: {description}", "Expenses", expenseId);

        entry.AddLine(accounts[StandardAccountCodes.OperatingExpenses], amount, 0, description);
        entry.AddLine(accounts[StandardAccountCodes.CashOnHand], 0, amount, "Cash paid");

        return FinalizeAndAdd(entry);
    }

    private JournalEntry CreateEntry(Guid tenantId, Guid branchId, string entryNumber, string description, string sourceModule, Guid sourceDocumentId)
    {
        var today = DateOnly.FromDateTime(_dateTimeProvider.UtcNow.UtcDateTime);
        return new JournalEntry(tenantId, branchId, entryNumber, today, description, sourceModule, sourceDocumentId);
    }

    private JournalEntry FinalizeAndAdd(JournalEntry entry)
    {
        var result = entry.Post(_currentUserService.UserId, _dateTimeProvider.UtcNow);
        if (result.IsFailure)
            throw new InvalidOperationException(result.ErrorMessage);

        _dbContext.JournalEntries.Add(entry);
        return entry;
    }
}

