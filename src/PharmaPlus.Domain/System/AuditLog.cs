using PharmaPlus.Domain.Common;

namespace PharmaPlus.Domain.System;

/// <summary>
/// Immutable audit trail entry for security, financial, and inventory compliance.
/// </summary>
public sealed class AuditLog : BaseEntity
{
    private AuditLog() { } // EF Core

    public AuditLog(
        Guid? tenantId,
        Guid? branchId,
        Guid? userId,
        string action,
        string entityName,
        string entityId,
        string? oldValuesJson,
        string? newValuesJson,
        string? ipAddress)
    {
        TenantId = tenantId;
        BranchId = branchId;
        UserId = userId;
        Action = action;
        EntityName = entityName;
        EntityId = entityId;
        OldValuesJson = oldValuesJson;
        NewValuesJson = newValuesJson;
        IpAddress = ipAddress;
        OccurredAtUtc = DateTimeOffset.UtcNow;
    }

    public Guid? TenantId { get; private set; }
    public Guid? BranchId { get; private set; }
    public Guid? UserId { get; private set; }
    public string Action { get; private set; } = string.Empty;
    public string EntityName { get; private set; } = string.Empty;
    public string EntityId { get; private set; } = string.Empty;
    public string? OldValuesJson { get; private set; }
    public string? NewValuesJson { get; private set; }
    public string? IpAddress { get; private set; }
    public DateTimeOffset OccurredAtUtc { get; private set; }
}

