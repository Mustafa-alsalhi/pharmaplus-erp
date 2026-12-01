using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PharmaPlus.Application.Common.Interfaces;
using PharmaPlus.Domain.Accounting;
using PharmaPlus.Domain.Identity;
using PharmaPlus.Infrastructure.Accounting;
using PharmaPlus.Infrastructure.Identity;
using PharmaPlus.Infrastructure.Persistence;

namespace PharmaPlus.API.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
public sealed class AccountingController : ControllerBase
{
    private readonly PharmaPlusDbContext _dbContext;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUserService _currentUserService;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly IAccountingPostingService _accountingService;

    public AccountingController(
        PharmaPlusDbContext dbContext,
        ITenantContext tenantContext,
        ICurrentUserService currentUserService,
        IDateTimeProvider dateTimeProvider,
        IAccountingPostingService accountingService)
    {
        _dbContext = dbContext;
        _tenantContext = tenantContext;
        _currentUserService = currentUserService;
        _dateTimeProvider = dateTimeProvider;
        _accountingService = accountingService;
    }

    public sealed record JournalLineInput(Guid AccountId, decimal DebitAmount, decimal CreditAmount, string? Memo = null);
    public sealed record CreateJournalEntryRequest(Guid? BranchId, string EntryNumber, DateOnly EntryDate, string Description, List<JournalLineInput> Lines, bool PostImmediately = true);

    [HttpGet("chart-of-accounts")]
    [HasPermission(Permissions.AccountingView)]
    public async Task<IActionResult> GetChartOfAccounts(CancellationToken ct)
    {
        if (!_tenantContext.HasTenant) return Forbid();
        var tenantId = _tenantContext.TenantId!.Value;
        await _accountingService.EnsureStandardChartOfAccountsAsync(tenantId, ct);

        var accounts = await _dbContext.ChartOfAccounts.AsNoTracking()
            .Where(a => a.TenantId == tenantId)
            .OrderBy(a => a.AccountCode)
            .Select(a => new { a.Id, a.AccountCode, a.NameEn, a.NameAr, a.AccountType, a.IsPostable })
            .ToListAsync(ct);

        return Ok(accounts);
    }

    [HttpPost("journal-entries")]
    [HasPermission(Permissions.AccountingPost)]
    public async Task<IActionResult> CreateJournalEntry([FromBody] CreateJournalEntryRequest request, CancellationToken ct)
    {
        if (!_tenantContext.HasTenant) return Forbid();
        var tenantId = _tenantContext.TenantId!.Value;

        var entry = new JournalEntry(tenantId, request.BranchId, request.EntryNumber, request.EntryDate, request.Description, "Manual");
        foreach (var line in request.Lines)
            entry.AddLine(line.AccountId, line.DebitAmount, line.CreditAmount, line.Memo);

        if (request.PostImmediately)
        {
            var postResult = entry.Post(_currentUserService.UserId, _dateTimeProvider.UtcNow);
            if (postResult.IsFailure)
                return BadRequest(new { code = postResult.ErrorCode, message = postResult.ErrorMessage });
        }

        _dbContext.JournalEntries.Add(entry);
        await _dbContext.SaveChangesAsync(ct);

        return Created($"/api/v1/accounting/journal-entries/{entry.Id}", new
        {
            entry.Id,
            entry.EntryNumber,
            entry.Status,
            entry.TotalDebits,
            entry.TotalCredits
        });
    }

    [HttpGet("trial-balance")]
    [HasPermission(Permissions.AccountingView)]
    public async Task<IActionResult> GetTrialBalance(CancellationToken ct)
    {
        if (!_tenantContext.HasTenant) return Forbid();
        var tenantId = _tenantContext.TenantId!.Value;

        var postedLines = await _dbContext.JournalEntries.AsNoTracking()
            .Where(j => j.TenantId == tenantId && j.Status == JournalEntryStatus.Posted)
            .SelectMany(j => j.Lines)
            .Select(l => new
            {
                l.AccountId,
                l.Account.AccountCode,
                l.Account.NameEn,
                l.Account.NameAr,
                l.Account.AccountType,
                l.DebitAmount,
                l.CreditAmount
            })
            .ToListAsync(ct);

        var rows = postedLines
            .GroupBy(l => new { l.AccountId, l.AccountCode, l.NameEn, l.NameAr, l.AccountType })
            .Select(g => new
            {
                g.Key.AccountCode,
                g.Key.NameEn,
                g.Key.NameAr,
                g.Key.AccountType,
                TotalDebit = g.Sum(x => x.DebitAmount),
                TotalCredit = g.Sum(x => x.CreditAmount),
                NetBalance = g.Sum(x => x.DebitAmount - x.CreditAmount)
            })
            .OrderBy(r => r.AccountCode)
            .ToList();

        return Ok(new
        {
            Rows = rows,
            TotalDebits = rows.Sum(r => r.TotalDebit),
            TotalCredits = rows.Sum(r => r.TotalCredit),
            IsBalanced = rows.Sum(r => r.TotalDebit) == rows.Sum(r => r.TotalCredit)
        });
    }

    [HttpGet("income-statement")]
    [HasPermission(Permissions.AccountingView)]
    public async Task<IActionResult> GetIncomeStatement(CancellationToken ct)
    {
        if (!_tenantContext.HasTenant) return Forbid();
        var tenantId = _tenantContext.TenantId!.Value;

        var lines = await _dbContext.JournalEntries.AsNoTracking()
            .Where(j => j.TenantId == tenantId && j.Status == JournalEntryStatus.Posted)
            .SelectMany(j => j.Lines)
            .Where(l => l.Account.AccountType == AccountType.Revenue || l.Account.AccountType == AccountType.Expense)
            .Select(l => new { l.Account.AccountType, l.Account.AccountCode, l.Account.NameEn, l.DebitAmount, l.CreditAmount })
            .ToListAsync(ct);

        var totalRevenue = lines.Where(l => l.AccountType == AccountType.Revenue).Sum(l => l.CreditAmount - l.DebitAmount);
        var totalExpenses = lines.Where(l => l.AccountType == AccountType.Expense).Sum(l => l.DebitAmount - l.CreditAmount);

        return Ok(new
        {
            TotalRevenue = totalRevenue,
            TotalExpenses = totalExpenses,
            NetIncome = totalRevenue - totalExpenses
        });
    }

    [HttpGet("balance-sheet")]
    [HasPermission(Permissions.AccountingView)]
    public async Task<IActionResult> GetBalanceSheet(CancellationToken ct)
    {
        if (!_tenantContext.HasTenant) return Forbid();
        var tenantId = _tenantContext.TenantId!.Value;

        var lines = await _dbContext.JournalEntries.AsNoTracking()
            .Where(j => j.TenantId == tenantId && j.Status == JournalEntryStatus.Posted)
            .SelectMany(j => j.Lines)
            .Select(l => new { l.Account.AccountType, l.DebitAmount, l.CreditAmount })
            .ToListAsync(ct);

        var assets = lines.Where(l => l.AccountType == AccountType.Asset).Sum(l => l.DebitAmount - l.CreditAmount);
        var liabilities = lines.Where(l => l.AccountType == AccountType.Liability).Sum(l => l.CreditAmount - l.DebitAmount);
        var equity = lines.Where(l => l.AccountType == AccountType.Equity).Sum(l => l.CreditAmount - l.DebitAmount);
        var retainedEarnings =
            lines.Where(l => l.AccountType == AccountType.Revenue).Sum(l => l.CreditAmount - l.DebitAmount) -
            lines.Where(l => l.AccountType == AccountType.Expense).Sum(l => l.DebitAmount - l.CreditAmount);

        return Ok(new
        {
            TotalAssets = assets,
            TotalLiabilities = liabilities,
            TotalEquity = equity + retainedEarnings,
            Reconciles = assets == (liabilities + equity + retainedEarnings)
        });
    }
}

