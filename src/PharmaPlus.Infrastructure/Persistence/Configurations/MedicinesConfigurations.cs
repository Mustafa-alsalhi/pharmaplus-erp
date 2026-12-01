using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PharmaPlus.Domain.Medicines;

namespace PharmaPlus.Infrastructure.Persistence.Configurations;

public sealed class MedicineCategoryConfiguration : IEntityTypeConfiguration<MedicineCategory>
{
    public void Configure(EntityTypeBuilder<MedicineCategory> builder)
    {
        builder.ToTable("MedicineCategories", "med");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Code).HasMaxLength(32).IsRequired();
        builder.HasIndex(x => new { x.TenantId, x.Code }).IsUnique();
        builder.Property(x => x.NameEn).HasMaxLength(200).IsRequired();
        builder.Property(x => x.NameAr).HasMaxLength(200).IsRequired();
        builder.Property(x => x.RowVersion).IsRowVersion();

        builder.HasOne(x => x.ParentCategory)
            .WithMany()
            .HasForeignKey(x => x.ParentCategoryId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class ManufacturerConfiguration : IEntityTypeConfiguration<Manufacturer>
{
    public void Configure(EntityTypeBuilder<Manufacturer> builder)
    {
        builder.ToTable("Manufacturers", "med");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Code).HasMaxLength(32).IsRequired();
        builder.HasIndex(x => new { x.TenantId, x.Code }).IsUnique();
        builder.Property(x => x.NameEn).HasMaxLength(200).IsRequired();
        builder.Property(x => x.NameAr).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Country).HasMaxLength(100);
        builder.Property(x => x.Phone).HasMaxLength(32);
        builder.Property(x => x.Email).HasMaxLength(150);
        builder.Property(x => x.RowVersion).IsRowVersion();
    }
}

public sealed class UnitOfMeasureConfiguration : IEntityTypeConfiguration<UnitOfMeasure>
{
    public void Configure(EntityTypeBuilder<UnitOfMeasure> builder)
    {
        builder.ToTable("UnitsOfMeasure", "med");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Code).HasMaxLength(24).IsRequired();
        builder.HasIndex(x => new { x.TenantId, x.Code }).IsUnique();
        builder.Property(x => x.NameEn).HasMaxLength(100).IsRequired();
        builder.Property(x => x.NameAr).HasMaxLength(100).IsRequired();
        builder.Property(x => x.RowVersion).IsRowVersion();
    }
}

public sealed class MedicineConfiguration : IEntityTypeConfiguration<Medicine>
{
    public void Configure(EntityTypeBuilder<Medicine> builder)
    {
        builder.ToTable("Medicines", "med");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.SKU).HasMaxLength(64).IsRequired();
        builder.HasIndex(x => new { x.TenantId, x.SKU }).IsUnique();

        builder.Property(x => x.ArabicName).HasMaxLength(250).IsRequired();
        builder.Property(x => x.EnglishName).HasMaxLength(250).IsRequired();
        builder.Property(x => x.GenericName).HasMaxLength(250);
        builder.Property(x => x.BrandName).HasMaxLength(200);
        builder.Property(x => x.ActiveIngredient).HasMaxLength(250);
        builder.Property(x => x.Strength).HasMaxLength(100);
        builder.Property(x => x.DosageForm).HasMaxLength(100);
        builder.Property(x => x.PackageSize).HasMaxLength(100);
        builder.Property(x => x.PrimaryBarcode).HasMaxLength(64);
        builder.Property(x => x.StorageInstructions).HasMaxLength(300);
        builder.Property(x => x.ProductImageUrl).HasMaxLength(500);
        builder.Property(x => x.Description).HasMaxLength(2000);

        builder.Property(x => x.PurchasePrice).HasPrecision(18, 4);
        builder.Property(x => x.SellingPrice).HasPrecision(18, 4);
        builder.Property(x => x.WholesalePrice).HasPrecision(18, 4);
        builder.Property(x => x.MinimumStock).HasPrecision(18, 4);
        builder.Property(x => x.ReorderLevel).HasPrecision(18, 4);
        builder.Property(x => x.RowVersion).IsRowVersion();

        builder.HasIndex(x => new { x.TenantId, x.PrimaryBarcode });
        builder.HasIndex(x => new { x.TenantId, x.EnglishName });
        builder.HasIndex(x => new { x.TenantId, x.ArabicName });

        builder.HasOne(x => x.Category)
            .WithMany()
            .HasForeignKey(x => x.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Manufacturer)
            .WithMany()
            .HasForeignKey(x => x.ManufacturerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.BaseUnit)
            .WithMany()
            .HasForeignKey(x => x.BaseUnitId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class MedicineBarcodeConfiguration : IEntityTypeConfiguration<MedicineBarcode>
{
    public void Configure(EntityTypeBuilder<MedicineBarcode> builder)
    {
        builder.ToTable("MedicineBarcodes", "med");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Barcode).HasMaxLength(64).IsRequired();
        builder.HasIndex(x => new { x.TenantId, x.Barcode }).IsUnique();
        builder.Property(x => x.RowVersion).IsRowVersion();

        builder.HasOne(x => x.Medicine)
            .WithMany(m => m.Barcodes)
            .HasForeignKey(x => x.MedicineId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.UnitOfMeasure)
            .WithMany()
            .HasForeignKey(x => x.UnitOfMeasureId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class MedicineUnitConversionConfiguration : IEntityTypeConfiguration<MedicineUnitConversion>
{
    public void Configure(EntityTypeBuilder<MedicineUnitConversion> builder)
    {
        builder.ToTable("MedicineUnitConversions", "med");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.ConversionFactor).HasPrecision(18, 4);
        builder.Property(x => x.RowVersion).IsRowVersion();

        builder.HasIndex(x => new { x.TenantId, x.MedicineId, x.FromUnitId, x.ToUnitId }).IsUnique();

        builder.HasOne(x => x.Medicine)
            .WithMany(m => m.UnitConversions)
            .HasForeignKey(x => x.MedicineId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.FromUnit)
            .WithMany()
            .HasForeignKey(x => x.FromUnitId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.ToUnit)
            .WithMany()
            .HasForeignKey(x => x.ToUnitId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class ProductPriceConfiguration : IEntityTypeConfiguration<ProductPrice>
{
    public void Configure(EntityTypeBuilder<ProductPrice> builder)
    {
        builder.ToTable("ProductPrices", "med");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.PurchasePrice).HasPrecision(18, 4);
        builder.Property(x => x.SellingPrice).HasPrecision(18, 4);
        builder.Property(x => x.WholesalePrice).HasPrecision(18, 4);
        builder.Property(x => x.RowVersion).IsRowVersion();

        builder.HasIndex(x => new { x.TenantId, x.MedicineId, x.BranchId, x.UnitOfMeasureId }).IsUnique();

        builder.HasOne(x => x.Medicine)
            .WithMany(m => m.Prices)
            .HasForeignKey(x => x.MedicineId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.UnitOfMeasure)
            .WithMany()
            .HasForeignKey(x => x.UnitOfMeasureId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class ProductPriceHistoryConfiguration : IEntityTypeConfiguration<ProductPriceHistory>
{
    public void Configure(EntityTypeBuilder<ProductPriceHistory> builder)
    {
        builder.ToTable("ProductPriceHistories", "med");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.OldSellingPrice).HasPrecision(18, 4);
        builder.Property(x => x.NewSellingPrice).HasPrecision(18, 4);
        builder.Property(x => x.OldPurchasePrice).HasPrecision(18, 4);
        builder.Property(x => x.NewPurchasePrice).HasPrecision(18, 4);
        builder.Property(x => x.Reason).HasMaxLength(300);
        builder.HasIndex(x => new { x.TenantId, x.MedicineId, x.ChangedAtUtc });
    }
}

