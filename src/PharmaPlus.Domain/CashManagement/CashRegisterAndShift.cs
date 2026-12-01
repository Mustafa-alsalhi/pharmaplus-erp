using PharmaPlus.Domain.Common;

namespace PharmaPlus.Domain.CashManagement;

public sealed class CashRegister : BranchEntity
{
    private CashRegister() { }

    public CashRegister(Guid tenantId, Guid branchId, string code, string nameEn, string nameAr)
    {
        SetTenant(tenantId);
        SetBranch(branchId);
        Code = code.Trim().ToUpperInvariant();
        NameEn = nameEn.Trim();
        NameAr = nameAr.Trim();
        IsActive = true;
    }

    public string Code { get; private set; } = string.Empty;
    public string NameEn { get; private set; } = string.Empty;
    public string NameAr { get; private set; } = string.Empty;
    public bool IsActive { get; private set; } = true;
}

public enum ShiftStatus
{
    Open = 1,
    Closed = 2,
    Approved = 3
}

public sealed class CashShift : BranchEntity
{
    private CashShift() { }

    public CashShift(Guid tenantId, Guid branchId, Guid cashRegisterId, Guid cashierUserId, decimal openingBalance)
    {
        if (openingBalance < 0) throw new ArgumentOutOfRangeException(nameof(openingBalance));
        SetTenant(tenantId);
        SetBranch(branchId);
        CashRegisterId = cashRegisterId;
        CashierUserId = cashierUserId;
        OpeningBalance = openingBalance;
        ExpectedBalance = openingBalance;
        Status = ShiftStatus.Open;
        OpenedAtUtc = DateTimeOffset.UtcNow;
    }

    public Guid CashRegisterId { get; private set; }
    public Guid CashierUserId { get; private set; }
    public DateTimeOffset OpenedAtUtc { get; private set; }
    public DateTimeOffset? ClosedAtUtc { get; private set; }
    public decimal OpeningBalance { get; private set; }
    public decimal ExpectedBalance { get; private set; }
    public decimal? ActualClosingBalance { get; private set; }
    public decimal? CashDifference { get; private set; }
    public ShiftStatus Status { get; private set; } = ShiftStatus.Open;
    public Guid? ApprovedBy { get; private set; }
    public string? Notes { get; private set; }

    public void ApplyCashMovement(decimal delta)
    {
        if (Status != ShiftStatus.Open)
            throw new InvalidOperationException("Cannot modify a closed or approved shift.");
        ExpectedBalance += delta;
    }

    public void Close(decimal actualBalance, string? notes = null)
    {
        if (Status != ShiftStatus.Open)
            throw new InvalidOperationException("Shift is already closed.");
        if (actualBalance < 0)
            throw new ArgumentOutOfRangeException(nameof(actualBalance));

        ActualClosingBalance = actualBalance;
        CashDifference = actualBalance - ExpectedBalance;
        ClosedAtUtc = DateTimeOffset.UtcNow;
        Status = ShiftStatus.Closed;
        Notes = notes?.Trim();
    }

    public void Approve(Guid approvedBy)
    {
        if (Status != ShiftStatus.Closed)
            throw new InvalidOperationException("Only closed shifts can be approved.");
        ApprovedBy = approvedBy;
        Status = ShiftStatus.Approved;
    }
}

public enum CashTransactionType
{
    OpeningBalance = 1,
    CashSale = 2,
    CardSale = 3,
    ElectronicSale = 4,
    CashRefund = 5,
    Expense = 6,
    Deposit = 7,
    Withdrawal = 8
}

public sealed class CashTransaction : BaseEntity, IBranchScoped
{
    private CashTransaction() { }

    public CashTransaction(
        Guid tenantId,
        Guid branchId,
        Guid cashShiftId,
        CashTransactionType transactionType,
        decimal amount,
        string referenceType,
        Guid? referenceId,
        Guid? performedBy,
        string? notes = null)
    {
        TenantId = tenantId;
        BranchId = branchId;
        CashShiftId = cashShiftId;
        TransactionType = transactionType;
        Amount = amount;
        ReferenceType = referenceType;
        ReferenceId = referenceId;
        PerformedBy = performedBy;
        Notes = notes?.Trim();
        OccurredAtUtc = DateTimeOffset.UtcNow;
    }

    public Guid TenantId { get; private set; }
    public Guid BranchId { get; private set; }
    public Guid CashShiftId { get; private set; }
    public CashTransactionType TransactionType { get; private set; }
    public decimal Amount { get; private set; }
    public string ReferenceType { get; private set; } = string.Empty;
    public Guid? ReferenceId { get; private set; }
    public Guid? PerformedBy { get; private set; }
    public string? Notes { get; private set; }
    public DateTimeOffset OccurredAtUtc { get; private set; }
}

public sealed class ExpenseCategory : TenantEntity
{
    private ExpenseCategory() { }

    public ExpenseCategory(Guid tenantId, string code, string nameEn, string nameAr)
    {
        SetTenant(tenantId);
        Code = code.Trim().ToUpperInvariant();
        NameEn = nameEn.Trim();
        NameAr = nameAr.Trim();
    }

    public string Code { get; private set; } = string.Empty;
    public string NameEn { get; private set; } = string.Empty;
    public string NameAr { get; private set; } = string.Empty;
}

public sealed class Expense : BranchEntity
{
    private Expense() { }

    public Expense(
        Guid tenantId,
        Guid branchId,
        Guid expenseCategoryId,
        string expenseNumber,
        decimal amount,
        string description,
        Guid? cashShiftId = null)
    {
        if (amount <= 0) throw new ArgumentOutOfRangeException(nameof(amount));
        SetTenant(tenantId);
        SetBranch(branchId);
        ExpenseCategoryId = expenseCategoryId;
        ExpenseNumber = expenseNumber.Trim().ToUpperInvariant();
        Amount = amount;
        Description = description.Trim();
        CashShiftId = cashShiftId;
        IncurredAtUtc = DateTimeOffset.UtcNow;
    }

    public Guid ExpenseCategoryId { get; private set; }
    public Guid? CashShiftId { get; private set; }
    public string ExpenseNumber { get; private set; } = string.Empty;
    public decimal Amount { get; private set; }
    public string Description { get; private set; } = string.Empty;
    public DateTimeOffset IncurredAtUtc { get; private set; }
}

