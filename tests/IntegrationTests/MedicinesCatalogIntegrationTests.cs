using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace PharmaPlus.IntegrationTests;

public sealed class MedicinesCatalogIntegrationTests : IClassFixture<TenantIsolationAndAuthTests.PharmaPlusTestFactory>
{
    private readonly TenantIsolationAndAuthTests.PharmaPlusTestFactory _factory;

    public MedicinesCatalogIntegrationTests(TenantIsolationAndAuthTests.PharmaPlusTestFactory factory)
    {
        _factory = factory;
    }

    private sealed record LoginResult(string AccessToken, string RefreshToken, Guid? TenantId);
    private sealed record IdResponse(Guid Id);
    private sealed record BarcodeLookupDto(Guid MedicineId, string UnitCode, decimal SellingPrice);
    private sealed record PriceHistoryDto(decimal OldSellingPrice, decimal NewSellingPrice, string? Reason);

    private async Task<string> LoginAsAsync(HttpClient client, string email, string password)
    {
        var resp = await client.PostAsJsonAsync("/api/v1/auth/login", new { Email = email, Password = password });
        resp.EnsureSuccessStatusCode();
        var result = (await resp.Content.ReadFromJsonAsync<LoginResult>())!;
        return result.AccessToken;
    }

    [Fact]
    public async Task Medicine_Catalog_BarcodeLookup_BranchPricing_And_TenantIsolation_Work()
    {
        var (_, branchAId, _, _) = await _factory.SeedTwoTenantsAsync();
        var client = _factory.CreateClient();

        var tokenA = await LoginAsAsync(client, "ownerA@test.local", "Test@1234!");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokenA);

        // 1. Create Category & Unit in Tenant A
        var catResp = await client.PostAsJsonAsync("/api/v1/medicine-categories", new
        {
            Code = "ANALG",
            NameEn = "Analgesics",
            NameAr = "مسكنات"
        });
        Assert.Equal(HttpStatusCode.Created, catResp.StatusCode);
        var categoryId = (await catResp.Content.ReadFromJsonAsync<IdResponse>())!.Id;

        var boxResp = await client.PostAsJsonAsync("/api/v1/units", new { Code = "BOX", NameEn = "Box", NameAr = "علبة" });
        Assert.Equal(HttpStatusCode.Created, boxResp.StatusCode);
        var boxId = (await boxResp.Content.ReadFromJsonAsync<IdResponse>())!.Id;

        var stripResp = await client.PostAsJsonAsync("/api/v1/units", new { Code = "STRIP", NameEn = "Strip", NameAr = "شريط" });
        Assert.Equal(HttpStatusCode.Created, stripResp.StatusCode);
        var stripId = (await stripResp.Content.ReadFromJsonAsync<IdResponse>())!.Id;

        // 2. Create Medicine with Primary Barcode
        var medResp = await client.PostAsJsonAsync("/api/v1/medicines", new
        {
            SKU = "PAN-500",
            ArabicName = "بانادول 500 ملغ",
            EnglishName = "Panadol 500mg",
            CategoryId = categoryId,
            BaseUnitId = boxId,
            PurchasePrice = 8.00m,
            SellingPrice = 12.00m,
            WholesalePrice = 10.00m,
            PrimaryBarcode = "628100000001"
        });
        Assert.Equal(HttpStatusCode.Created, medResp.StatusCode);
        var medicineId = (await medResp.Content.ReadFromJsonAsync<IdResponse>())!.Id;

        // 3. Add secondary strip barcode + unit conversion (1 Box = 3 Strips)
        var secBarcodeResp = await client.PostAsJsonAsync($"/api/v1/medicines/{medicineId}/barcodes", new
        {
            Barcode = "628100000002",
            UnitOfMeasureId = stripId,
            IsPrimary = false
        });
        Assert.Equal(HttpStatusCode.Created, secBarcodeResp.StatusCode);

        var convResp = await client.PostAsJsonAsync($"/api/v1/medicines/{medicineId}/unit-conversions", new
        {
            FromUnitId = boxId,
            ToUnitId = stripId,
            ConversionFactor = 3m
        });
        Assert.Equal(HttpStatusCode.Created, convResp.StatusCode);

        // 4. Set Branch A specific price (13.50 instead of 12.00)
        var priceResp = await client.PutAsJsonAsync($"/api/v1/medicines/{medicineId}/prices", new
        {
            BranchId = branchAId,
            UnitOfMeasureId = boxId,
            PurchasePrice = 8.00m,
            SellingPrice = 13.50m,
            WholesalePrice = 11.00m,
            Reason = "Branch A local pricing"
        });
        Assert.Equal(HttpStatusCode.OK, priceResp.StatusCode);

        // 5. Fast POS Barcode Lookup returns Branch A price
        var lookupResp = await client.GetAsync($"/api/v1/medicines/by-barcode/628100000001?branchId={branchAId}");
        Assert.Equal(HttpStatusCode.OK, lookupResp.StatusCode);
        var lookup = (await lookupResp.Content.ReadFromJsonAsync<BarcodeLookupDto>())!;
        Assert.Equal(medicineId, lookup.MedicineId);
        Assert.Equal("BOX", lookup.UnitCode);
        Assert.Equal(13.50m, lookup.SellingPrice);

        // 6. Verify Price History has 2 entries (initial + branch update)
        var historyResp = await client.GetAsync($"/api/v1/medicines/{medicineId}/price-history");
        Assert.Equal(HttpStatusCode.OK, historyResp.StatusCode);
        var history = await historyResp.Content.ReadFromJsonAsync<List<PriceHistoryDto>>();
        Assert.NotNull(history);
        Assert.Equal(2, history.Count);
        Assert.Contains(history, h => h.NewSellingPrice == 13.50m && h.Reason == "Branch A local pricing");

        // 7. Tenant B cannot see Tenant A's medicine or barcode
        var tokenB = await LoginAsAsync(client, "ownerB@test.local", "Test@1234!");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokenB);

        var crossGetResp = await client.GetAsync($"/api/v1/medicines/{medicineId}");
        Assert.Equal(HttpStatusCode.NotFound, crossGetResp.StatusCode);

        var crossBarcodeResp = await client.GetAsync("/api/v1/medicines/by-barcode/628100000001");
        Assert.Equal(HttpStatusCode.NotFound, crossBarcodeResp.StatusCode);
    }
}

