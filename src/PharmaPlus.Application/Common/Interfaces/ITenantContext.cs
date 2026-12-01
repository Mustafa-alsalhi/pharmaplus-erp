namespace PharmaPlus.Application.Common.Interfaces;

/// <summary>
/// Provides the authenticated, server-validated tenant and branch context for the current request.
/// Never populated from untrusted client headers or request bodies.
/// </summary>
public interface ITenantContext
{
    Guid? TenantId { get; }
    Guid? BranchId { get; }
    bool IsPlatformAdmin { get; }
    bool HasTenant => TenantId.HasValue && TenantId.Value != Guid.Empty;
}

