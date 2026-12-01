using PharmaPlus.Domain.Common;

namespace PharmaPlus.Domain.Organizations;

/// <summary>
/// Represents a physical pharmacy branch belonging to a tenant.
/// </summary>
public sealed class Branch : TenantEntity
{
    private Branch() { } // EF Core

    public Branch(
        Guid tenantId,
        string code,
        string nameEn,
        string nameAr,
        bool isMainBranch = false)
    {
        SetTenant(tenantId);
        Code = code.Trim().ToUpperInvariant();
        NameEn = nameEn.Trim();
        NameAr = nameAr.Trim();
        IsMainBranch = isMainBranch;
        IsActive = true;
    }

    public string Code { get; private set; } = string.Empty;
    public string NameEn { get; private set; } = string.Empty;
    public string NameAr { get; private set; } = string.Empty;
    public string? Address { get; private set; }
    public string? Phone { get; private set; }
    public bool IsMainBranch { get; private set; }
    public bool IsActive { get; private set; } = true;
    public bool AllowNegativeStock { get; private set; }

    public Tenant Tenant { get; private set; } = null!;

    private readonly List<Warehouse> _warehouses = [];
    public IReadOnlyCollection<Warehouse> Warehouses => _warehouses.AsReadOnly();

    private readonly List<Device> _devices = [];
    public IReadOnlyCollection<Device> Devices => _devices.AsReadOnly();

    public void UpdateDetails(string nameEn, string nameAr, string? address, string? phone, bool allowNegativeStock)
    {
        NameEn = nameEn.Trim();
        NameAr = nameAr.Trim();
        Address = address?.Trim();
        Phone = phone?.Trim();
        AllowNegativeStock = allowNegativeStock;
    }

    public void Activate() => IsActive = true;
    public void Deactivate() => IsActive = false;
}

