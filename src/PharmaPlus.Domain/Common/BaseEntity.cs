namespace PharmaPlus.Domain.Common;

/// <summary>
/// Base class for all domain entities with GUID identity and domain event tracking.
/// </summary>
public abstract class BaseEntity
{
    private readonly List<IDomainEvent> _domainEvents = [];

    public Guid Id { get; protected set; } = Guid.NewGuid();

    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    public void AddDomainEvent(IDomainEvent domainEvent)
    {
        _domainEvents.Add(domainEvent);
    }

    public void ClearDomainEvents()
    {
        _domainEvents.Clear();
    }
}

/// <summary>
/// Contract for entities supporting soft deletion.
/// </summary>
public interface ISoftDeletable
{
    bool IsDeleted { get; }
    DateTimeOffset? DeletedAtUtc { get; }
    Guid? DeletedBy { get; }
    void SoftDelete(Guid? deletedBy, DateTimeOffset deletedAtUtc);
}

/// <summary>
/// Contract for entities scoped to a specific tenant.
/// </summary>
public interface ITenantScoped
{
    Guid TenantId { get; }
}

/// <summary>
/// Contract for entities scoped to a specific branch within a tenant.
/// </summary>
public interface IBranchScoped : ITenantScoped
{
    Guid BranchId { get; }
}

/// <summary>
/// Base class for auditable entities with UTC timestamps and user attribution.
/// </summary>
public abstract class AuditableEntity : BaseEntity
{
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public Guid? CreatedBy { get; set; }
    public DateTimeOffset? UpdatedAtUtc { get; set; }
    public Guid? UpdatedBy { get; set; }
}

/// <summary>
/// Base class for tenant-isolated auditable entities with optimistic concurrency and soft delete.
/// </summary>
public abstract class TenantEntity : AuditableEntity, ITenantScoped, ISoftDeletable
{
    public Guid TenantId { get; protected set; }
    public bool IsDeleted { get; protected set; }
    public DateTimeOffset? DeletedAtUtc { get; protected set; }
    public Guid? DeletedBy { get; protected set; }
    public byte[] RowVersion { get; protected set; } = [];

    public void SetTenant(Guid tenantId)
    {
        if (tenantId == Guid.Empty)
            throw new ArgumentException("TenantId cannot be empty.", nameof(tenantId));
        TenantId = tenantId;
    }

    public virtual void SoftDelete(Guid? deletedBy, DateTimeOffset deletedAtUtc)
    {
        IsDeleted = true;
        DeletedBy = deletedBy;
        DeletedAtUtc = deletedAtUtc;
    }
}

/// <summary>
/// Base class for branch-scoped entities within a tenant.
/// </summary>
public abstract class BranchEntity : TenantEntity, IBranchScoped
{
    public Guid BranchId { get; protected set; }

    public void SetBranch(Guid branchId)
    {
        if (branchId == Guid.Empty)
            throw new ArgumentException("BranchId cannot be empty.", nameof(branchId));
        BranchId = branchId;
    }
}

