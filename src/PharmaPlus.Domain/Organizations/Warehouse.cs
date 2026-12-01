using PharmaPlus.Domain.Common;

namespace PharmaPlus.Domain.Organizations;

/// <summary>
/// Represents a stock storage location (dispensary, main store, cold chain, quarantine) within a branch.
/// </summary>
public sealed class Warehouse : BranchEntity
{
    private Warehouse() { } // EF Core

    public Warehouse(
        Guid tenantId,
        Guid branchId,
        string code,
        string nameEn,
        string nameAr,
        bool isDefault = false)
    {
        SetTenant(tenantId);
        SetBranch(branchId);
        Code = code.Trim().ToUpperInvariant();
        NameEn = nameEn.Trim();
        NameAr = nameAr.Trim();
        IsDefault = isDefault;
        IsActive = true;
    }

    public string Code { get; private set; } = string.Empty;
    public string NameEn { get; private set; } = string.Empty;
    public string NameAr { get; private set; } = string.Empty;
    public bool IsDefault { get; private set; }
    public bool IsActive { get; private set; } = true;

    public Branch Branch { get; private set; } = null!;
}

