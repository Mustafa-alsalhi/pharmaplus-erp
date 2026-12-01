using PharmaPlus.Domain.Common;

namespace PharmaPlus.Domain.Accounting;

public enum AccountType
{
    Asset = 1,
    Liability = 2,
    Equity = 3,
    Revenue = 4,
    Expense = 5
}

public sealed class ChartOfAccount : TenantEntity
{
    private ChartOfAccount() { }

    public ChartOfAccount(
        Guid tenantId,
        string accountCode,
        string nameEn,
        string nameAr,
        AccountType accountType,
        Guid? parentAccountId = null,
        bool isPostable = true)
    {
        SetTenant(tenantId);
        AccountCode = accountCode.Trim();
        NameEn = nameEn.Trim();
        NameAr = nameAr.Trim();
        AccountType = accountType;
        ParentAccountId = parentAccountId;
        IsPostable = isPostable;
        IsActive = true;
    }

    public string AccountCode { get; private set; } = string.Empty;
    public string NameEn { get; private set; } = string.Empty;
    public string NameAr { get; private set; } = string.Empty;
    public AccountType AccountType { get; private set; }
    public Guid? ParentAccountId { get; private set; }
    public bool IsPostable { get; private set; } = true;
    public bool IsActive { get; private set; } = true;
}

public enum JournalEntryStatus
{
    Draft = 1,
    Posted = 2,
    Reversed = 3
}

/// <summary>
/// Double-entry accounting journal entry.
/// Enforces TotalDebits == TotalCredits before posting and immutability once posted.
/// </summary>
public sealed class JournalEntry : TenantEntity
{
    private JournalEntry() { }

    public JournalEntry(
        Guid tenantId,
        Guid? branchId,
        string entryNumber,
        DateOnly entryDate,
        string description,
        string sourceModule,
        Guid? sourceDocumentId = null,
        string currencyCode = "USD",
        decimal exchangeRate = 1m)
    {
        SetTenant(tenantId);
        BranchId = branchId;
        EntryNumber = entryNumber.Trim().ToUpperInvariant();
        EntryDate = entryDate;
        Description = description.Trim();
        SourceModule = sourceModule;
        SourceDocumentId = sourceDocumentId;
        CurrencyCode = currencyCode.Trim().ToUpperInvariant();
        ExchangeRate = exchangeRate <= 0 ? 1m : exchangeRate;
        Status = JournalEntryStatus.Draft;
    }

    public Guid? BranchId { get; private set; }
    public string EntryNumber { get; private set; } = string.Empty;
    public DateOnly EntryDate { get; private set; }
    public string Description { get; private set; } = string.Empty;
    public string SourceModule { get; private set; } = string.Empty;
    public Guid? SourceDocumentId { get; private set; }
    public string CurrencyCode { get; private set; } = "USD";
    public decimal ExchangeRate { get; private set; } = 1m;
    public JournalEntryStatus Status { get; private set; } = JournalEntryStatus.Draft;
    public DateTimeOffset? PostedAtUtc { get; private set; }
    public Guid? PostedBy { get; private set; }
    public Guid? ReversedByEntryId { get; private set; }

    private readonly List<JournalEntryLine> _lines = [];
    public IReadOnlyCollection<JournalEntryLine> Lines => _lines.AsReadOnly();

    public decimal TotalDebits => _lines.Sum(l => l.DebitAmount);
    public decimal TotalCredits => _lines.Sum(l => l.CreditAmount);
    public bool IsBalanced => _lines.Count >= 2 && TotalDebits > 0 && TotalDebits == TotalCredits;

    public void AddLine(Guid accountId, decimal debitAmount, decimal creditAmount, string? memo = null)
    {
        if (Status != JournalEntryStatus.Draft)
            throw new InvalidOperationException("Posted or reversed journal entries cannot be modified.");
        if (debitAmount < 0 || creditAmount < 0)
            throw new ArgumentOutOfRangeException(nameof(debitAmount), "Amounts cannot be negative.");
        if ((debitAmount > 0 && creditAmount > 0) || (debitAmount == 0 && creditAmount == 0))
            throw new ArgumentException("A journal line must have either a positive debit OR a positive credit.");

        _lines.Add(new JournalEntryLine(Id, accountId, debitAmount, creditAmount, memo));
    }

    public Result Post(Guid? postedBy, DateTimeOffset postedAtUtc)
    {
        if (Status != JournalEntryStatus.Draft)
            return Result.Failure("ACC_ALREADY_POSTED", "Only Draft journal entries can be posted.");

        if (!IsBalanced)
            return Result.Failure("ACC_UNBALANCED", $"Journal entry is unbalanced. Debits={TotalDebits}, Credits={TotalCredits}.");

        Status = JournalEntryStatus.Posted;
        PostedBy = postedBy;
        PostedAtUtc = postedAtUtc;
        return Result.Success();
    }

    public JournalEntry CreateReversal(string reversalEntryNumber, DateOnly reversalDate, string reason)
    {
        if (Status != JournalEntryStatus.Posted)
            throw new InvalidOperationException("Only posted entries can be reversed.");

        var reversal = new JournalEntry(
            TenantId,
            BranchId,
            reversalEntryNumber,
            reversalDate,
            $"REVERSAL of {EntryNumber}: {reason}",
            SourceModule,
            Id,
            CurrencyCode,
            ExchangeRate);

        foreach (var line in _lines)
        {
            reversal.AddLine(line.AccountId, line.CreditAmount, line.DebitAmount, $"Reversal: {line.Memo}");
        }

        Status = JournalEntryStatus.Reversed;
        ReversedByEntryId = reversal.Id;
        return reversal;
    }
}

public sealed class JournalEntryLine : BaseEntity
{
    private JournalEntryLine() { }

    public JournalEntryLine(Guid journalEntryId, Guid accountId, decimal debitAmount, decimal creditAmount, string? memo)
    {
        JournalEntryId = journalEntryId;
        AccountId = accountId;
        DebitAmount = Math.Round(debitAmount, 4, MidpointRounding.AwayFromZero);
        CreditAmount = Math.Round(creditAmount, 4, MidpointRounding.AwayFromZero);
        Memo = memo?.Trim();
    }

    public Guid JournalEntryId { get; private set; }
    public Guid AccountId { get; private set; }
    public ChartOfAccount Account { get; private set; } = null!;
    public decimal DebitAmount { get; private set; }
    public decimal CreditAmount { get; private set; }
    public string? Memo { get; private set; }
}

