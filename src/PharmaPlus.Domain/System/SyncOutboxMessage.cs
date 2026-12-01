using PharmaPlus.Domain.Common;

namespace PharmaPlus.Domain.System;

/// <summary>
/// Transactional Outbox record for reliable domain event publishing and offline-to-cloud synchronization.
/// </summary>
public sealed class SyncOutboxMessage : BaseEntity
{
    private SyncOutboxMessage() { } // EF Core

    public SyncOutboxMessage(
        Guid? tenantId,
        Guid? branchId,
        string eventType,
        string payloadJson,
        int schemaVersion = 1)
    {
        TenantId = tenantId;
        BranchId = branchId;
        EventType = eventType;
        PayloadJson = payloadJson;
        SchemaVersion = schemaVersion;
        OccurredAtUtc = DateTimeOffset.UtcNow;
    }

    public Guid? TenantId { get; private set; }
    public Guid? BranchId { get; private set; }
    public string EventType { get; private set; } = string.Empty;
    public string PayloadJson { get; private set; } = string.Empty;
    public int SchemaVersion { get; private set; } = 1;
    public DateTimeOffset OccurredAtUtc { get; private set; }
    public DateTimeOffset? ProcessedAtUtc { get; private set; }
    public int RetryCount { get; private set; }
    public string? LastError { get; private set; }

    public void MarkProcessed(DateTimeOffset processedAtUtc)
    {
        ProcessedAtUtc = processedAtUtc;
        LastError = null;
    }

    public void MarkFailed(string error)
    {
        RetryCount++;
        LastError = error;
    }
}

