using PharmaPlus.Domain.Common;

namespace PharmaPlus.Domain.Medicines;

public sealed class UnitOfMeasure : TenantEntity
{
    private UnitOfMeasure() { } // EF Core

    public UnitOfMeasure(Guid tenantId, string code, string nameEn, string nameAr)
    {
        SetTenant(tenantId);
        Code = code.Trim().ToUpperInvariant();
        NameEn = nameEn.Trim();
        NameAr = nameAr.Trim();
        IsActive = true;
    }

    public string Code { get; private set; } = string.Empty;
    public string NameEn { get; private set; } = string.Empty;
    public string NameAr { get; private set; } = string.Empty;
    public bool IsActive { get; private set; } = true;
}

