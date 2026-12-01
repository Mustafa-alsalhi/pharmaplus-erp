using PharmaPlus.Domain.Common;

namespace PharmaPlus.Domain.Medicines;

public enum ProductType
{
    Medicine = 1,
    MedicalSupply = 2,
    Cosmetics = 3,
    BabyProduct = 4,
    PersonalCare = 5,
    Healthcare = 6,
    Other = 7
}

public sealed class Medicine : TenantEntity
{
    private Medicine() { } // EF Core

    public Medicine(
        Guid tenantId,
        string sku,
        string arabicName,
        string englishName,
        Guid categoryId,
        Guid baseUnitId,
        decimal purchasePrice,
        decimal sellingPrice,
        ProductType productType = ProductType.Medicine)
    {
        if (purchasePrice < 0) throw new ArgumentOutOfRangeException(nameof(purchasePrice));
        if (sellingPrice < 0) throw new ArgumentOutOfRangeException(nameof(sellingPrice));

        SetTenant(tenantId);
        SKU = sku.Trim().ToUpperInvariant();
        ArabicName = arabicName.Trim();
        EnglishName = englishName.Trim();
        CategoryId = categoryId;
        BaseUnitId = baseUnitId;
        PurchasePrice = purchasePrice;
        SellingPrice = sellingPrice;
        ProductType = productType;
        IsActive = true;
    }

    public string SKU { get; private set; } = string.Empty;
    public string ArabicName { get; private set; } = string.Empty;
    public string EnglishName { get; private set; } = string.Empty;
    public string? GenericName { get; private set; }
    public string? BrandName { get; private set; }
    public ProductType ProductType { get; private set; } = ProductType.Medicine;

    public Guid CategoryId { get; private set; }
    public MedicineCategory Category { get; private set; } = null!;

    public Guid? ManufacturerId { get; private set; }
    public Manufacturer? Manufacturer { get; private set; }

    public Guid BaseUnitId { get; private set; }
    public UnitOfMeasure BaseUnit { get; private set; } = null!;

    public string? ActiveIngredient { get; private set; }
    public string? Strength { get; private set; }
    public string? DosageForm { get; private set; }
    public string? PackageSize { get; private set; }
    public string? PrimaryBarcode { get; private set; }

    public decimal PurchasePrice { get; private set; }
    public decimal SellingPrice { get; private set; }
    public decimal WholesalePrice { get; private set; }
    public decimal MinimumStock { get; private set; }
    public decimal ReorderLevel { get; private set; }

    public bool RequiresPrescription { get; private set; }
    public string? StorageInstructions { get; private set; }
    public string? ProductImageUrl { get; private set; }
    public string? Description { get; private set; }
    public bool IsActive { get; private set; } = true;

    private readonly List<MedicineBarcode> _barcodes = [];
    public IReadOnlyCollection<MedicineBarcode> Barcodes => _barcodes.AsReadOnly();

    private readonly List<MedicineUnitConversion> _unitConversions = [];
    public IReadOnlyCollection<MedicineUnitConversion> UnitConversions => _unitConversions.AsReadOnly();

    private readonly List<ProductPrice> _prices = [];
    public IReadOnlyCollection<ProductPrice> Prices => _prices.AsReadOnly();

    public void UpdateDetails(
        string arabicName,
        string englishName,
        string? genericName,
        string? brandName,
        Guid categoryId,
        Guid? manufacturerId,
        string? activeIngredient,
        string? strength,
        string? dosageForm,
        string? packageSize,
        decimal minimumStock,
        decimal reorderLevel,
        bool requiresPrescription,
        string? storageInstructions,
        string? description,
        ProductType productType,
        bool isActive)
    {
        ArabicName = arabicName.Trim();
        EnglishName = englishName.Trim();
        GenericName = genericName?.Trim();
        BrandName = brandName?.Trim();
        CategoryId = categoryId;
        ManufacturerId = manufacturerId;
        ActiveIngredient = activeIngredient?.Trim();
        Strength = strength?.Trim();
        DosageForm = dosageForm?.Trim();
        PackageSize = packageSize?.Trim();
        MinimumStock = Math.Max(0, minimumStock);
        ReorderLevel = Math.Max(0, reorderLevel);
        RequiresPrescription = requiresPrescription;
        StorageInstructions = storageInstructions?.Trim();
        Description = description?.Trim();
        ProductType = productType;
        IsActive = isActive;
    }

    public void SetPrimaryBarcode(string? barcode)
    {
        PrimaryBarcode = string.IsNullOrWhiteSpace(barcode) ? null : barcode.Trim();
    }

    public void UpdateDefaultPrices(decimal purchasePrice, decimal sellingPrice, decimal wholesalePrice)
    {
        if (purchasePrice < 0) throw new ArgumentOutOfRangeException(nameof(purchasePrice));
        if (sellingPrice < 0) throw new ArgumentOutOfRangeException(nameof(sellingPrice));
        if (wholesalePrice < 0) throw new ArgumentOutOfRangeException(nameof(wholesalePrice));

        PurchasePrice = purchasePrice;
        SellingPrice = sellingPrice;
        WholesalePrice = wholesalePrice;
    }
}

public sealed class MedicineBarcode : TenantEntity
{
    private MedicineBarcode() { }

    public MedicineBarcode(Guid tenantId, Guid medicineId, Guid unitOfMeasureId, string barcode, bool isPrimary = false)
    {
        SetTenant(tenantId);
        MedicineId = medicineId;
        UnitOfMeasureId = unitOfMeasureId;
        Barcode = barcode.Trim();
        IsPrimary = isPrimary;
    }

    public Guid MedicineId { get; private set; }
    public Medicine Medicine { get; private set; } = null!;
    public Guid UnitOfMeasureId { get; private set; }
    public UnitOfMeasure UnitOfMeasure { get; private set; } = null!;
    public string Barcode { get; private set; } = string.Empty;
    public bool IsPrimary { get; private set; }
}

public sealed class MedicineUnitConversion : TenantEntity
{
    private MedicineUnitConversion() { }

    public MedicineUnitConversion(Guid tenantId, Guid medicineId, Guid fromUnitId, Guid toUnitId, decimal conversionFactor)
    {
        if (conversionFactor <= 0)
            throw new ArgumentOutOfRangeException(nameof(conversionFactor), "Conversion factor must be positive.");
        if (fromUnitId == toUnitId)
            throw new ArgumentException("FromUnit and ToUnit must be different.");

        SetTenant(tenantId);
        MedicineId = medicineId;
        FromUnitId = fromUnitId;
        ToUnitId = toUnitId;
        ConversionFactor = conversionFactor;
    }

    public Guid MedicineId { get; private set; }
    public Medicine Medicine { get; private set; } = null!;
    public Guid FromUnitId { get; private set; }
    public UnitOfMeasure FromUnit { get; private set; } = null!;
    public Guid ToUnitId { get; private set; }
    public UnitOfMeasure ToUnit { get; private set; } = null!;
    public decimal ConversionFactor { get; private set; }
}

public sealed class ProductPrice : TenantEntity
{
    private ProductPrice() { }

    public ProductPrice(
        Guid tenantId,
        Guid medicineId,
        Guid? branchId,
        Guid unitOfMeasureId,
        decimal purchasePrice,
        decimal sellingPrice,
        decimal wholesalePrice)
    {
        SetTenant(tenantId);
        MedicineId = medicineId;
        BranchId = branchId;
        UnitOfMeasureId = unitOfMeasureId;
        PurchasePrice = purchasePrice;
        SellingPrice = sellingPrice;
        WholesalePrice = wholesalePrice;
        EffectiveFromUtc = DateTimeOffset.UtcNow;
        IsActive = true;
    }

    public Guid MedicineId { get; private set; }
    public Medicine Medicine { get; private set; } = null!;
    public Guid? BranchId { get; private set; }
    public Guid UnitOfMeasureId { get; private set; }
    public UnitOfMeasure UnitOfMeasure { get; private set; } = null!;
    public decimal PurchasePrice { get; private set; }
    public decimal SellingPrice { get; private set; }
    public decimal WholesalePrice { get; private set; }
    public DateTimeOffset EffectiveFromUtc { get; private set; }
    public bool IsActive { get; private set; } = true;

    public void UpdatePrice(decimal purchasePrice, decimal sellingPrice, decimal wholesalePrice)
    {
        PurchasePrice = purchasePrice;
        SellingPrice = sellingPrice;
        WholesalePrice = wholesalePrice;
        EffectiveFromUtc = DateTimeOffset.UtcNow;
    }
}

public sealed class ProductPriceHistory : BaseEntity, ITenantScoped
{
    private ProductPriceHistory() { }

    public ProductPriceHistory(
        Guid tenantId,
        Guid medicineId,
        Guid? branchId,
        Guid unitOfMeasureId,
        decimal oldSellingPrice,
        decimal newSellingPrice,
        decimal oldPurchasePrice,
        decimal newPurchasePrice,
        Guid? changedBy,
        string? reason)
    {
        TenantId = tenantId;
        MedicineId = medicineId;
        BranchId = branchId;
        UnitOfMeasureId = unitOfMeasureId;
        OldSellingPrice = oldSellingPrice;
        NewSellingPrice = newSellingPrice;
        OldPurchasePrice = oldPurchasePrice;
        NewPurchasePrice = newPurchasePrice;
        ChangedBy = changedBy;
        Reason = reason?.Trim();
        ChangedAtUtc = DateTimeOffset.UtcNow;
    }

    public Guid TenantId { get; private set; }
    public Guid MedicineId { get; private set; }
    public Guid? BranchId { get; private set; }
    public Guid UnitOfMeasureId { get; private set; }
    public decimal OldSellingPrice { get; private set; }
    public decimal NewSellingPrice { get; private set; }
    public decimal OldPurchasePrice { get; private set; }
    public decimal NewPurchasePrice { get; private set; }
    public Guid? ChangedBy { get; private set; }
    public string? Reason { get; private set; }
    public DateTimeOffset ChangedAtUtc { get; private set; }
}

