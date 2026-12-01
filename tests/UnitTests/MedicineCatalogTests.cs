using PharmaPlus.Domain.Medicines;

namespace PharmaPlus.UnitTests;

public sealed class MedicineCatalogTests
{
    [Fact]
    public void Medicine_Creation_NormalizesSkuAndValidatesPrices()
    {
        var tenantId = Guid.NewGuid();
        var catId = Guid.NewGuid();
        var unitId = Guid.NewGuid();

        var med = new Medicine(tenantId, "med-001", "بنادول إكسترا", "Panadol Extra", catId, unitId, 10.50m, 15.00m);

        Assert.Equal("MED-001", med.SKU);
        Assert.Equal(10.50m, med.PurchasePrice);
        Assert.Equal(15.00m, med.SellingPrice);
        Assert.True(med.IsActive);

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new Medicine(tenantId, "MED-002", "اسم", "Name", catId, unitId, -1m, 10m));
    }

    [Fact]
    public void MedicineUnitConversion_RejectsZeroFactorOrSameUnit()
    {
        var tenantId = Guid.NewGuid();
        var medId = Guid.NewGuid();
        var boxId = Guid.NewGuid();
        var stripId = Guid.NewGuid();

        var conversion = new MedicineUnitConversion(tenantId, medId, boxId, stripId, 3m);
        Assert.Equal(3m, conversion.ConversionFactor);

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new MedicineUnitConversion(tenantId, medId, boxId, stripId, 0m));

        Assert.Throws<ArgumentException>(() =>
            new MedicineUnitConversion(tenantId, medId, boxId, boxId, 2m));
    }
}

