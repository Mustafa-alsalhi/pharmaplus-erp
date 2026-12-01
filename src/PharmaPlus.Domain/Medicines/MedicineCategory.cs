using PharmaPlus.Domain.Common;

namespace PharmaPlus.Domain.Medicines;

public sealed class MedicineCategory : TenantEntity
{
    private MedicineCategory() { } // EF Core

    public MedicineCategory(
        Guid tenantId,
        string code,
        string nameEn,
        string nameAr,
        Guid? parentCategoryId = null)
    {
        SetTenant(tenantId);
        Code = code.Trim().ToUpperInvariant();
        NameEn = nameEn.Trim();
        NameAr = nameAr.Trim();
        ParentCategoryId = parentCategoryId;
        IsActive = true;
    }

    public string Code { get; private set; } = string.Empty;
    public string NameEn { get; private set; } = string.Empty;
    public string NameAr { get; private set; } = string.Empty;
    public Guid? ParentCategoryId { get; private set; }
    public bool IsActive { get; private set; } = true;

    public MedicineCategory? ParentCategory { get; private set; }

    public void Update(string nameEn, string nameAr, Guid? parentCategoryId, bool isActive)
    {
        NameEn = nameEn.Trim();
        NameAr = nameAr.Trim();
        ParentCategoryId = parentCategoryId;
        IsActive = isActive;
    }
}

