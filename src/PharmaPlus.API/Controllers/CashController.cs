using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PharmaPlus.Application.Common.Interfaces;
using PharmaPlus.Domain.CashManagement;
using PharmaPlus.Domain.Identity;
using PharmaPlus.Infrastructure.Accounting;
using PharmaPlus.Infrastructure.Identity;
using PharmaPlus.Infrastructure.Persistence;

namespace PharmaPlus.API.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
public sealed class CashController : ControllerBase
{
    private readonly PharmaPlusDbContext _dbContext;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUserService _currentUserService;
    private readonly IAccountingPostingService _accountingService;

    public CashController(
        PharmaPlusDbContext dbContext,
        ITenantContext tenantContext,
        ICurrentUserService currentUserService,
        IAccountingPostingService accountingService)
    {
        _dbContext = dbContext;
        _tenantContext = tenantContext;
        _currentUserService = currentUserService;
        _accountingService = accountingService;
    }

    public sealed record CreateRegisterRequest(Guid BranchId, string Code, string NameEn, string NameAr);
    public sealed record OpenShiftRequest(Guid BranchId, Guid CashRegisterId, decimal OpeningBalance);
    public sealed record CloseShiftRequest(decimal ActualClosingBalance, string? Notes = null);
    public sealed record CreateExpenseRequest(Guid BranchId, Guid ExpenseCategoryId, string ExpenseNumber, decimal Amount, string Description, Guid? CashShiftId = null);

    [HttpPost("registers")]
    [HasPermission(Permissions.BranchesManage)]
    public async Task<IActionResult> CreateRegister([FromBody] CreateRegisterRequest request, CancellationToken ct)
    {
        if (!_tenantContext.HasTenant) return Forbid();
        var reg = new CashRegister(_tenantContext.TenantId!.Value, request.BranchId, request.Code, request.NameEn, request.NameAr);
        _dbContext.CashRegisters.Add(reg);
        await _dbContext.SaveChangesAsync(ct);
        return Created($"/api/v1/cash/registers/{reg.Id}", new { reg.Id, reg.Code, reg.NameEn, reg.NameAr });
    }

    [HttpPost("shifts/open")]
    [HasPermission(Permissions.SalesCreate)]
    public async Task<IActionResult> OpenShift([FromBody] OpenShiftRequest request, CancellationToken ct)
    {
        if (!_tenantContext.HasTenant || _currentUserService.UserId is null) return Forbid();
        var tenantId = _tenantContext.TenantId!.Value;

        var shift = new CashShift(tenantId, request.BranchId, request.CashRegisterId, _currentUserService.UserId.Value, request.OpeningBalance);
        _dbContext.CashShifts.Add(shift);
        _dbContext.CashTransactions.Add(new CashTransaction(
            tenantId, request.BranchId, shift.Id, CashTransactionType.OpeningBalance,
            request.OpeningBalance, "CashShift", shift.Id, _currentUserService.UserId, "Opening balance"));

        await _dbContext.SaveChangesAsync(ct);
        return Created($"/api/v1/cash/shifts/{shift.Id}", new { shift.Id, shift.OpeningBalance, shift.ExpectedBalance, shift.Status });
    }

    [HttpPost("shifts/{id:guid}/close")]
    [HasPermission(Permissions.SalesCreate)]
    public async Task<IActionResult> CloseShift(Guid id, [FromBody] CloseShiftRequest request, CancellationToken ct)
    {
        if (!_tenantContext.HasTenant) return Forbid();
        var shift = await _dbContext.CashShifts.FirstOrDefaultAsync(s => s.Id == id && s.TenantId == _tenantContext.TenantId!.Value, ct);
        if (shift is null) return NotFound();

        shift.Close(request.ActualClosingBalance, request.Notes);
        await _dbContext.SaveChangesAsync(ct);

        return Ok(new
        {
            shift.Id,
            shift.OpeningBalance,
            shift.ExpectedBalance,
            shift.ActualClosingBalance,
            shift.CashDifference,
            shift.Status
        });
    }

    [HttpPost("expenses")]
    [HasPermission(Permissions.AccountingPost)]
    public async Task<IActionResult> RecordExpense([FromBody] CreateExpenseRequest request, CancellationToken ct)
    {
        if (!_tenantContext.HasTenant) return Forbid();
        var tenantId = _tenantContext.TenantId!.Value;

        var expense = new Expense(tenantId, request.BranchId, request.ExpenseCategoryId, request.ExpenseNumber, request.Amount, request.Description, request.CashShiftId);
        _dbContext.Expenses.Add(expense);

        if (request.CashShiftId.HasValue)
        {
            var shift = await _dbContext.CashShifts.FirstOrDefaultAsync(s => s.Id == request.CashShiftId.Value && s.TenantId == tenantId, ct);
            if (shift is null) return BadRequest(new { message = "Invalid CashShiftId." });
            shift.ApplyCashMovement(-request.Amount);
            _dbContext.CashTransactions.Add(new CashTransaction(
                tenantId, request.BranchId, shift.Id, CashTransactionType.Expense,
                -request.Amount, "Expense", expense.Id, _currentUserService.UserId, request.Description));
        }

        var journal = await _accountingService.PostExpenseAsync(tenantId, request.BranchId, expense.Id, expense.ExpenseNumber, request.Amount, request.Description, ct);
        await _dbContext.SaveChangesAsync(ct);

        return Created($"/api/v1/cash/expenses/{expense.Id}", new { expense.Id, expense.ExpenseNumber, expense.Amount, JournalEntryId = journal.Id });
    }
}

