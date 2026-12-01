using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using PharmaPlus.Application.Common.Interfaces;

namespace PharmaPlus.Infrastructure.Services;

/// <summary>
/// Resolves TenantId, BranchId, and PlatformAdmin status strictly from authenticated JWT/User claims.
/// Never reads untrusted client-supplied headers or query parameters.
/// </summary>
public sealed class HttpTenantContext : ITenantContext
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public HttpTenantContext(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public Guid? TenantId
    {
        get
        {
            var claim = _httpContextAccessor.HttpContext?.User?.FindFirstValue("tenant_id");
            return Guid.TryParse(claim, out var id) ? id : null;
        }
    }

    public Guid? BranchId
    {
        get
        {
            var claim = _httpContextAccessor.HttpContext?.User?.FindFirstValue("branch_id");
            return Guid.TryParse(claim, out var id) ? id : null;
        }
    }

    public bool IsPlatformAdmin =>
        _httpContextAccessor.HttpContext?.User?.IsInRole("PlatformSuperAdmin") == true;
}

