using PharmaPlus.Domain.Common;

namespace PharmaPlus.Domain.Organizations;

/// <summary>
/// Represents an independent pharmacy organization or chain (multi-tenant root).
/// </summary>
public sealed class Tenant : AuditableEntity, ISoftDeletable
{
    private Tenant() { } // EF Core

    public Tenant(
        string code,
        string nameEn,
        string nameAr,
        string defaultCurrencyCode = "USD",
        string countryCode = "YE",
        string timeZoneId = "Asia/Aden")
    {
        Code = code.Trim().ToUpperInvariant();
        NameEn = nameEn.Trim();
        NameAr = nameAr.Trim();
        DefaultCurrencyCode = defaultCurrencyCode.Trim().ToUpperInvariant();
        CountryCode = countryCode.Trim().ToUpperInvariant();
        TimeZoneId = timeZoneId.Trim();
        IsActive = true;
    }

    public string Code { get; private set; } = string.Empty;
    public string NameEn { get; private set; } = string.Empty;
    public string NameAr { get; private set; } = string.Empty;
    public string DefaultCurrencyCode { get; private set; } = "USD";
    public string CountryCode { get; private set; } = "YE";
    public string TimeZoneId { get; private set; } = "Asia/Aden";
    public string? TaxRegistrationNumber { get; private set; }
    public string? Phone { get; private set; }
    public string? Email { get; private set; }
    public bool IsActive { get; private set; } = true;
    public bool IsDeleted { get; private set; }
    public DateTimeOffset? DeletedAtUtc { get; private set; }
    public Guid? DeletedBy { get; private set; }
    public byte[] RowVersion { get; private set; } = [];

    private readonly List<Branch> _branches = [];
    public IReadOnlyCollection<Branch> Branches => _branches.AsReadOnly();

    public void UpdateDetails(string nameEn, string nameAr, string? phone, string? email, string? taxRegistrationNumber)
    {
        NameEn = nameEn.Trim();
        NameAr = nameAr.Trim();
        Phone = phone?.Trim();
        Email = email?.Trim();
        TaxRegistrationNumber = taxRegistrationNumber?.Trim();
    }

    public void Deactivate() => IsActive = false;
    public void Activate() => IsActive = true;

    public void SoftDelete(Guid? deletedBy, DateTimeOffset deletedAtUtc)
    {
        IsDeleted = true;
        DeletedBy = deletedBy;
        DeletedAtUtc = deletedAtUtc;
        IsActive = false;
    }
}

