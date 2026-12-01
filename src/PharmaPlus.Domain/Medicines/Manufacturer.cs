using PharmaPlus.Domain.Common;

namespace PharmaPlus.Domain.Medicines;

public sealed class Manufacturer : TenantEntity
{
    private Manufacturer() { } // EF Core

    public Manufacturer(
        Guid tenantId,
        string code,
        string nameEn,
        string nameAr,
        string? country = null)
    {
        SetTenant(tenantId);
        Code = code.Trim().ToUpperInvariant();
        NameEn = nameEn.Trim();
        NameAr = nameAr.Trim();
        Country = country?.Trim();
        IsActive = true;
    }

    public string Code { get; private set; } = string.Empty;
    public string NameEn { get; private set; } = string.Empty;
    public string NameAr { get; private set; } = string.Empty;
    public string? Country { get; private set; }
    public string? Phone { get; private set; }
    public string? Email { get; private set; }
    public bool IsActive { get; private set; } = true;

    public void Update(string nameEn, string nameAr, string? country, string? phone, string? email, bool isActive)
    {
        NameEn = nameEn.Trim();
        NameAr = nameAr.Trim();
        Country = country?.Trim();
        Phone = phone?.Trim();
        Email = email?.Trim();
        IsActive = isActive;
    }
}

