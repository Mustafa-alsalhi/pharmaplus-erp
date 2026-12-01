using PharmaPlus.Domain.Common;

namespace PharmaPlus.Domain.SaaS;

public enum SubscriptionTier
{
    Trial = 1,
    Starter = 2,
    Professional = 3,
    Business = 4,
    Enterprise = 5
}

public enum SubscriptionStatus
{
    Active = 1,
    GracePeriod = 2,
    Suspended = 3,
    Expired = 4,
    Cancelled = 5
}

public sealed class SubscriptionPlan : BaseEntity
{
    private SubscriptionPlan() { }

    public SubscriptionPlan(string code, string nameEn, string nameAr, SubscriptionTier tier, decimal monthlyPrice, int maxBranches, int maxUsers)
    {
        Code = code.Trim().ToUpperInvariant();
        NameEn = nameEn.Trim();
        NameAr = nameAr.Trim();
        Tier = tier;
        MonthlyPrice = monthlyPrice;
        MaxBranches = maxBranches;
        MaxUsers = maxUsers;
        IsActive = true;
    }

    public string Code { get; private set; } = string.Empty;
    public string NameEn { get; private set; } = string.Empty;
    public string NameAr { get; private set; } = string.Empty;
    public SubscriptionTier Tier { get; private set; }
    public decimal MonthlyPrice { get; private set; }
    public int MaxBranches { get; private set; }
    public int MaxUsers { get; private set; }
    public bool IsActive { get; private set; } = true;
}

public sealed class TenantSubscription : TenantEntity
{
    private TenantSubscription() { }

    public TenantSubscription(Guid tenantId, Guid planId, DateTimeOffset startsAtUtc, DateTimeOffset expiresAtUtc, int maxBranches, int maxUsers)
    {
        SetTenant(tenantId);
        PlanId = planId;
        StartsAtUtc = startsAtUtc;
        ExpiresAtUtc = expiresAtUtc;
        MaxBranches = maxBranches;
        MaxUsers = maxUsers;
        Status = SubscriptionStatus.Active;
    }

    public Guid PlanId { get; private set; }
    public SubscriptionPlan Plan { get; private set; } = null!;
    public DateTimeOffset StartsAtUtc { get; private set; }
    public DateTimeOffset ExpiresAtUtc { get; private set; }
    public int MaxBranches { get; private set; }
    public int MaxUsers { get; private set; }
    public SubscriptionStatus Status { get; private set; }

    public bool IsEntitled(DateTimeOffset asOfUtc) =>
        Status is SubscriptionStatus.Active or SubscriptionStatus.GracePeriod &&
        asOfUtc <= ExpiresAtUtc;
}

public sealed class SyncInboxMessage : BaseEntity
{
    private SyncInboxMessage() { }

    public SyncInboxMessage(Guid eventId, Guid tenantId, Guid branchId, string deviceIdentifier, string eventType, long sequenceNumber)
    {
        EventId = eventId;
        TenantId = tenantId;
        BranchId = branchId;
        DeviceIdentifier = deviceIdentifier;
        EventType = eventType;
        SequenceNumber = sequenceNumber;
        ReceivedAtUtc = DateTimeOffset.UtcNow;
    }

    public Guid EventId { get; private set; }
    public Guid TenantId { get; private set; }
    public Guid BranchId { get; private set; }
    public string DeviceIdentifier { get; private set; } = string.Empty;
    public string EventType { get; private set; } = string.Empty;
    public long SequenceNumber { get; private set; }
    public DateTimeOffset ReceivedAtUtc { get; private set; }
}

public sealed class IdempotencyRecord : BaseEntity
{
    private IdempotencyRecord() { }

    public IdempotencyRecord(Guid tenantId, string idempotencyKey, string operation, int statusCode, string responseJson)
    {
        TenantId = tenantId;
        IdempotencyKey = idempotencyKey;
        Operation = operation;
        StatusCode = statusCode;
        ResponseJson = responseJson;
        CreatedAtUtc = DateTimeOffset.UtcNow;
    }

    public Guid TenantId { get; private set; }
    public string IdempotencyKey { get; private set; } = string.Empty;
    public string Operation { get; private set; } = string.Empty;
    public int StatusCode { get; private set; }
    public string ResponseJson { get; private set; } = string.Empty;
    public DateTimeOffset CreatedAtUtc { get; private set; }
}

