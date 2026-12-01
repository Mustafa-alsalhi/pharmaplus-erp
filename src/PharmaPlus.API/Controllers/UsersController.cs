using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PharmaPlus.Application.Common.Interfaces;
using PharmaPlus.Application.Common.Models;
using PharmaPlus.Domain.Identity;
using PharmaPlus.Infrastructure.Identity;
using PharmaPlus.Infrastructure.Persistence;

namespace PharmaPlus.API.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
public sealed class UsersController : ControllerBase
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly PharmaPlusDbContext _dbContext;
    private readonly ITenantContext _tenantContext;

    public UsersController(
        UserManager<ApplicationUser> userManager,
        PharmaPlusDbContext dbContext,
        ITenantContext tenantContext)
    {
        _userManager = userManager;
        _dbContext = dbContext;
        _tenantContext = tenantContext;
    }

    public sealed record CreateUserRequest(
        string Email,
        string Password,
        string FullNameEn,
        string FullNameAr,
        Guid? DefaultBranchId,
        string RoleName,
        string PreferredLanguage = "ar");

    public sealed record UserDto(
        Guid Id,
        string Email,
        string FullNameEn,
        string FullNameAr,
        Guid? TenantId,
        Guid? DefaultBranchId,
        bool IsActive,
        DateTimeOffset CreatedAtUtc);

    [HttpGet]
    [HasPermission(Permissions.UsersManage)]
    public async Task<IActionResult> GetAll(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        if (!_tenantContext.HasTenant)
            return Forbid();

        var tenantId = _tenantContext.TenantId!.Value;
        pageNumber = Math.Max(1, pageNumber);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = _userManager.Users
            .AsNoTracking()
            .Where(u => !u.IsDeleted && u.TenantId == tenantId)
            .OrderBy(u => u.FullNameEn);

        var total = await query.CountAsync(ct);
        var items = await query
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(u => new UserDto(
                u.Id,
                u.Email ?? string.Empty,
                u.FullNameEn,
                u.FullNameAr,
                u.TenantId,
                u.DefaultBranchId,
                u.IsActive,
                u.CreatedAtUtc))
            .ToListAsync(ct);

        return Ok(new PagedResult<UserDto>(items, total, pageNumber, pageSize));
    }

    [HttpPost]
    [HasPermission(Permissions.UsersManage)]
    public async Task<IActionResult> Create([FromBody] CreateUserRequest request, CancellationToken ct)
    {
        if (!_tenantContext.HasTenant)
            return Forbid();

        if (string.Equals(request.RoleName, SystemRoles.PlatformSuperAdmin, StringComparison.OrdinalIgnoreCase))
            return Forbid();

        var tenantId = _tenantContext.TenantId!.Value;

        if (request.DefaultBranchId.HasValue)
        {
            var branchBelongsToTenant = await _dbContext.Branches
                .AnyAsync(b => b.Id == request.DefaultBranchId.Value && b.TenantId == tenantId, ct);
            if (!branchBelongsToTenant)
                return BadRequest(new { message = "Invalid DefaultBranchId for current tenant." });
        }

        var user = new ApplicationUser
        {
            UserName = request.Email.Trim(),
            Email = request.Email.Trim(),
            EmailConfirmed = true,
            TenantId = tenantId,
            DefaultBranchId = request.DefaultBranchId,
            FullNameEn = request.FullNameEn.Trim(),
            FullNameAr = request.FullNameAr.Trim(),
            PreferredLanguage = request.PreferredLanguage,
            IsActive = true
        };

        var createResult = await _userManager.CreateAsync(user, request.Password);
        if (!createResult.Succeeded)
            return BadRequest(new { errors = createResult.Errors.Select(e => e.Description) });

        var roleResult = await _userManager.AddToRoleAsync(user, request.RoleName);
        if (!roleResult.Succeeded)
            return BadRequest(new { errors = roleResult.Errors.Select(e => e.Description) });

        return CreatedAtAction(nameof(GetAll), new { id = user.Id }, new UserDto(
            user.Id,
            user.Email,
            user.FullNameEn,
            user.FullNameAr,
            user.TenantId,
            user.DefaultBranchId,
            user.IsActive,
            user.CreatedAtUtc));
    }

    [HttpPatch("{id:guid}/status")]
    [HasPermission(Permissions.UsersManage)]
    public async Task<IActionResult> SetStatus(Guid id, [FromQuery] bool isActive, CancellationToken ct)
    {
        if (!_tenantContext.HasTenant)
            return Forbid();

        var tenantId = _tenantContext.TenantId!.Value;
        var user = await _userManager.Users.FirstOrDefaultAsync(u => u.Id == id && u.TenantId == tenantId && !u.IsDeleted, ct);
        if (user is null)
            return NotFound();

        user.IsActive = isActive;
        await _userManager.UpdateAsync(user);
        return NoContent();
    }
}

