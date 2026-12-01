using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using PharmaPlus.Application.Common.Interfaces;
using PharmaPlus.Domain.System;
using PharmaPlus.Infrastructure.Identity;
using PharmaPlus.Infrastructure.Persistence;

namespace PharmaPlus.API.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
public sealed class AuthController : ControllerBase
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly PharmaPlusDbContext _dbContext;
    private readonly IJwtTokenService _jwtTokenService;
    private readonly ICurrentUserService _currentUserService;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly JwtOptions _jwtOptions;

    public AuthController(
        UserManager<ApplicationUser> userManager,
        PharmaPlusDbContext dbContext,
        IJwtTokenService jwtTokenService,
        ICurrentUserService currentUserService,
        IDateTimeProvider dateTimeProvider,
        IOptions<JwtOptions> jwtOptions)
    {
        _userManager = userManager;
        _dbContext = dbContext;
        _jwtTokenService = jwtTokenService;
        _currentUserService = currentUserService;
        _dateTimeProvider = dateTimeProvider;
        _jwtOptions = jwtOptions.Value;
    }

    public sealed record LoginRequest(string Email, string Password);
    public sealed record RefreshRequest(string RefreshToken);
    public sealed record ChangePasswordRequest(string CurrentPassword, string NewPassword);

    public sealed record AuthResponse(
        string AccessToken,
        DateTimeOffset ExpiresAtUtc,
        string RefreshToken,
        Guid UserId,
        string Email,
        Guid? TenantId,
        Guid? BranchId,
        IReadOnlyCollection<string> Roles,
        IReadOnlyCollection<string> Permissions);

    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken ct)
    {
        var user = await _userManager.Users
            .FirstOrDefaultAsync(u => u.NormalizedEmail == request.Email.Trim().ToUpperInvariant(), ct);

        if (user is null || user.IsDeleted || !user.IsActive)
            return Unauthorized(new { message = "Invalid credentials or account inactive." });

        var passwordValid = await _userManager.CheckPasswordAsync(user, request.Password);
        if (!passwordValid)
        {
            await _userManager.AccessFailedAsync(user);
            return Unauthorized(new { message = "Invalid credentials or account inactive." });
        }

        if (await _userManager.IsLockedOutAsync(user))
            return Unauthorized(new { message = "Account is temporarily locked." });

        await _userManager.ResetAccessFailedCountAsync(user);
        user.LastLoginAtUtc = _dateTimeProvider.UtcNow;
        await _userManager.UpdateAsync(user);

        var (roles, permissions) = await GetUserRolesAndPermissionsAsync(user, ct);
        var (accessToken, expiresAt) = _jwtTokenService.GenerateAccessToken(user, roles, permissions);

        var rawRefresh = _jwtTokenService.GenerateRefreshToken();
        var refreshHash = _jwtTokenService.HashToken(rawRefresh);

        _dbContext.RefreshTokens.Add(new RefreshToken
        {
            UserId = user.Id,
            TokenHash = refreshHash,
            ExpiresAtUtc = _dateTimeProvider.UtcNow.AddDays(_jwtOptions.RefreshTokenDays),
            CreatedAtUtc = _dateTimeProvider.UtcNow,
            CreatedByIp = _currentUserService.IpAddress
        });

        _dbContext.AuditLogs.Add(new AuditLog(
            user.TenantId,
            user.DefaultBranchId,
            user.Id,
            "UserLogin",
            nameof(ApplicationUser),
            user.Id.ToString(),
            null,
            null,
            _currentUserService.IpAddress));

        await _dbContext.SaveChangesAsync(ct);

        return Ok(new AuthResponse(
            accessToken,
            expiresAt,
            rawRefresh,
            user.Id,
            user.Email ?? string.Empty,
            user.TenantId,
            user.DefaultBranchId,
            roles,
            permissions));
    }

    [HttpPost("refresh")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Refresh([FromBody] RefreshRequest request, CancellationToken ct)
    {
        var tokenHash = _jwtTokenService.HashToken(request.RefreshToken);
        var existingToken = await _dbContext.RefreshTokens
            .Include(rt => rt.User)
            .FirstOrDefaultAsync(rt => rt.TokenHash == tokenHash, ct);

        if (existingToken is null)
            return Unauthorized(new { message = "Invalid refresh token." });

        // Reuse detection: if a revoked token is presented, revoke all active tokens for this user
        if (existingToken.IsRevoked)
        {
            var activeTokens = await _dbContext.RefreshTokens
                .Where(rt => rt.UserId == existingToken.UserId && rt.RevokedAtUtc == null)
                .ToListAsync(ct);

            foreach (var active in activeTokens)
                active.RevokedAtUtc = _dateTimeProvider.UtcNow;

            await _dbContext.SaveChangesAsync(ct);
            return Unauthorized(new { message = "Refresh token reuse detected. Session revoked." });
        }

        if (existingToken.IsExpired || !existingToken.User.IsActive || existingToken.User.IsDeleted)
            return Unauthorized(new { message = "Refresh token expired or user inactive." });

        var newRawRefresh = _jwtTokenService.GenerateRefreshToken();
        var newHash = _jwtTokenService.HashToken(newRawRefresh);

        existingToken.RevokedAtUtc = _dateTimeProvider.UtcNow;
        existingToken.ReplacedByTokenHash = newHash;

        _dbContext.RefreshTokens.Add(new RefreshToken
        {
            UserId = existingToken.UserId,
            TokenHash = newHash,
            ExpiresAtUtc = _dateTimeProvider.UtcNow.AddDays(_jwtOptions.RefreshTokenDays),
            CreatedAtUtc = _dateTimeProvider.UtcNow,
            CreatedByIp = _currentUserService.IpAddress
        });

        var (roles, permissions) = await GetUserRolesAndPermissionsAsync(existingToken.User, ct);
        var (accessToken, expiresAt) = _jwtTokenService.GenerateAccessToken(existingToken.User, roles, permissions);

        await _dbContext.SaveChangesAsync(ct);

        return Ok(new AuthResponse(
            accessToken,
            expiresAt,
            newRawRefresh,
            existingToken.User.Id,
            existingToken.User.Email ?? string.Empty,
            existingToken.User.TenantId,
            existingToken.User.DefaultBranchId,
            roles,
            permissions));
    }

    [HttpPost("logout")]
    [Authorize]
    public async Task<IActionResult> Logout([FromBody] RefreshRequest request, CancellationToken ct)
    {
        if (_currentUserService.UserId is null)
            return Unauthorized();

        var tokenHash = _jwtTokenService.HashToken(request.RefreshToken);
        var token = await _dbContext.RefreshTokens
            .FirstOrDefaultAsync(rt => rt.TokenHash == tokenHash && rt.UserId == _currentUserService.UserId, ct);

        if (token is not null && !token.IsRevoked)
        {
            token.RevokedAtUtc = _dateTimeProvider.UtcNow;
            await _dbContext.SaveChangesAsync(ct);
        }

        return NoContent();
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<IActionResult> Me(CancellationToken ct)
    {
        if (_currentUserService.UserId is null)
            return Unauthorized();

        var user = await _userManager.Users.FirstOrDefaultAsync(u => u.Id == _currentUserService.UserId, ct);
        if (user is null)
            return NotFound();

        var (roles, permissions) = await GetUserRolesAndPermissionsAsync(user, ct);

        return Ok(new
        {
            user.Id,
            user.Email,
            user.FullNameEn,
            user.FullNameAr,
            user.PreferredLanguage,
            user.TenantId,
            user.DefaultBranchId,
            Roles = roles,
            Permissions = permissions
        });
    }

    [HttpPost("change-password")]
    [Authorize]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest request, CancellationToken ct)
    {
        if (_currentUserService.UserId is null)
            return Unauthorized();

        var user = await _userManager.FindByIdAsync(_currentUserService.UserId.Value.ToString());
        if (user is null)
            return NotFound();

        var result = await _userManager.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);
        if (!result.Succeeded)
            return BadRequest(new { errors = result.Errors.Select(e => e.Description) });

        return NoContent();
    }

    private async Task<(IReadOnlyCollection<string> Roles, IReadOnlyCollection<string> Permissions)>
        GetUserRolesAndPermissionsAsync(ApplicationUser user, CancellationToken ct)
    {
        var roleNames = (await _userManager.GetRolesAsync(user)).ToArray();

        var permissions = await _dbContext.Roles
            .Where(r => r.Name != null && roleNames.Contains(r.Name))
            .SelectMany(r => r.RolePermissions)
            .Select(rp => rp.Permission.Code)
            .Distinct()
            .ToArrayAsync(ct);

        return (roleNames, permissions);
    }
}

