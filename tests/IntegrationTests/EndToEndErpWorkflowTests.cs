using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PharmaPlus.Domain.Sales;
using PharmaPlus.Infrastructure.Persistence;

namespace PharmaPlus.IntegrationTests;

public sealed class EndToEndErpWorkflowTests : IClassFixture<TenantIsolationAndAuthTests.PharmaPlusTestFactory>
{
    private readonly TenantIsolationAndAuthTests.PharmaPlusTestFactory _factory;

    public EndToEndErpWorkflowTests(TenantIsolationAndAuthTests.PharmaPlusTestFactory factory)
    {
        _factory = factory;
    }

    private sealed record LoginResult(string AccessToken, string RefreshToken, Guid? TenantId);
    private sealed record IdResponse(Guid Id);
    private sealed record TrialBalanceDto(decimal TotalDebits, decimal TotalCredits, bool IsBalanced);
    private sealed record BalanceSheetDto(decimal TotalAssets, decimal TotalLiabilities, decimal TotalEquity, bool Reconciles);
    private sealed record SyncPushResult(int Accepted, int DuplicatesSkipped);

    [Fact]
    public async Task Full_Pharmacy_Lifecycle_Purchasing_FEFO_POS_Return_Accounting_And_Sync_Work()
    {
        var (tenantAId, branchAId, _, _) = await _factory.SeedTwoTenantsAsync();
        var client = _factory.CreateClient();

        var loginResp = await client.PostAsJsonAsync("/api/v1/auth/login", new { Email = "ownerA@test.local", Password = "Test@1234!" });
        loginResp.EnsureSuccessStatusCode();
        var token = (await loginResp.Content.ReadFromJsonAsync<LoginResult>())!.AccessToken;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // Create default warehouse in Tenant A
        var whResp = await client.PostAsJsonAsync($"/api/v1/branches/{branchAId}/warehouses", new
        {
            Code = "WH-MAIN",
            NameEn = "Main Store",
            NameAr = "المستودع الرئيسي",
            IsDefault = true
        });
        Assert.Equal(HttpStatusCode.Created, whResp.StatusCode);
        var warehouseId = (await whResp.Content.ReadFromJsonAsync<IdResponse>())!.Id;

        // Create Category, Unit, Medicine
        var catId = (await (await client.PostAsJsonAsync("/api/v1/medicine-categories", new { Code = "ANTIB", NameEn = "Antibiotics", NameAr = "مضادات" }))
            .Content.ReadFromJsonAsync<IdResponse>())!.Id;
        var unitId = (await (await client.PostAsJsonAsync("/api/v1/units", new { Code = "TABBOX", NameEn = "Box", NameAr = "علبة" }))
            .Content.ReadFromJsonAsync<IdResponse>())!.Id;
        var medId = (await (await client.PostAsJsonAsync("/api/v1/medicines", new
        {
            SKU = "AMOX-500",
            ArabicName = "أموكسيسيلين 500",
            EnglishName = "Amoxicillin 500mg",
            CategoryId = catId,
            BaseUnitId = unitId,
            PurchasePrice = 10m,
            SellingPrice = 20m
        })).Content.ReadFromJsonAsync<IdResponse>())!.Id;

        // Create Supplier & Purchase Order
        var supId = (await (await client.PostAsJsonAsync("/api/v1/purchasing/suppliers", new
        {
            Code = "SUP-01",
            NameEn = "Global Pharma",
            NameAr = "العالمية للأدوية"
        })).Content.ReadFromJsonAsync<IdResponse>())!.Id;

        var poId = (await (await client.PostAsJsonAsync("/api/v1/purchasing/orders", new
        {
            BranchId = branchAId,
            WarehouseId = warehouseId,
            SupplierId = supId,
            OrderNumber = "PO-1001",
            Items = new[] { new { MedicineId = medId, OrderedQuantity = 20m, UnitCost = 10m } }
        })).Content.ReadFromJsonAsync<IdResponse>())!.Id;

        Assert.Equal(HttpStatusCode.OK, (await client.PostAsync($"/api/v1/purchasing/orders/{poId}/approve", null)).StatusCode);

        // Receive 2 batches with different expiry dates
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var receiveResp = await client.PostAsJsonAsync($"/api/v1/purchasing/orders/{poId}/receive", new
        {
            ReceiptNumber = "GRN-1001",
            Items = new[]
            {
                new { MedicineId = medId, BatchNumber = "LOT-EARLY", ExpiryDate = today.AddDays(30), Quantity = 5m, UnitCost = 10m, SellingPrice = 20m },
                new { MedicineId = medId, BatchNumber = "LOT-LATE", ExpiryDate = today.AddDays(180), Quantity = 15m, UnitCost = 10m, SellingPrice = 20m }
            }
        });
        Assert.Equal(HttpStatusCode.Created, receiveResp.StatusCode);

        // Open Cash Register & Shift
        var regId = (await (await client.PostAsJsonAsync("/api/v1/cash/registers", new { BranchId = branchAId, Code = "POS-1", NameEn = "POS 1", NameAr = "صندوق 1" }))
            .Content.ReadFromJsonAsync<IdResponse>())!.Id;
        var shiftId = (await (await client.PostAsJsonAsync("/api/v1/cash/shifts/open", new { BranchId = branchAId, CashRegisterId = regId, OpeningBalance = 100m }))
            .Content.ReadFromJsonAsync<IdResponse>())!.Id;

        // POS Checkout: sell 8 units -> must take 5 from LOT-EARLY and 3 from LOT-LATE (FEFO!)
        var idempotencyKey = Guid.NewGuid().ToString();
        var checkoutPayload = new
        {
            BranchId = branchAId,
            WarehouseId = warehouseId,
            CashShiftId = shiftId,
            CustomerId = (Guid?)null,
            InvoiceNumber = "INV-1001",
            IdempotencyKey = idempotencyKey,
            Items = new[] { new { MedicineId = medId, UnitOfMeasureId = unitId, Quantity = 8m, DiscountAmount = 0m, TaxAmount = 0m } },
            Payments = new[] { new { Method = PaymentMethod.Cash, Amount = 160m } }
        };

        var saleResp = await client.PostAsJsonAsync("/api/v1/pos/checkout", checkoutPayload);
        Assert.Equal(HttpStatusCode.Created, saleResp.StatusCode);
        var saleId = (await saleResp.Content.ReadFromJsonAsync<IdResponse>())!.Id;

        // Replay same IdempotencyKey -> must NOT deduct stock again
        var replayResp = await client.PostAsJsonAsync("/api/v1/pos/checkout", checkoutPayload);
        Assert.Equal(HttpStatusCode.OK, replayResp.StatusCode);

        // Verify LOT-EARLY has 0 left and LOT-LATE has 12 left
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PharmaPlusDbContext>();
            var batches = await db.Batches.IgnoreQueryFilters()
                .Where(b => b.TenantId == tenantAId && b.MedicineId == medId)
                .ToListAsync();

            Assert.Equal(0m, batches.First(b => b.BatchNumber == "LOT-EARLY").AvailableQuantity);
            Assert.Equal(12m, batches.First(b => b.BatchNumber == "LOT-LATE").AvailableQuantity);

            var saleItem = await db.SaleItems.FirstAsync(si => si.SaleId == saleId);

            // Process partial return of 2 resalable units
            var retResp = await client.PostAsJsonAsync($"/api/v1/pos/sales/{saleId}/return", new
            {
                CreditNoteNumber = "CN-1001",
                Reason = "Customer changed mind",
                Items = new[] { new { SaleItemId = saleItem.Id, Quantity = 2m, Disposition = ReturnDisposition.Resalable } }
            });
            Assert.Equal(HttpStatusCode.Created, retResp.StatusCode);
        }

        // Verify Trial Balance & Balance Sheet reconcile 100%
        var tb = await client.GetFromJsonAsync<TrialBalanceDto>("/api/v1/accounting/trial-balance");
        Assert.NotNull(tb);
        Assert.True(tb.IsBalanced);
        Assert.Equal(tb.TotalDebits, tb.TotalCredits);

        var bs = await client.GetFromJsonAsync<BalanceSheetDto>("/api/v1/accounting/balance-sheet");
        Assert.NotNull(bs);
        Assert.True(bs.Reconciles);

        // Verify Offline Sync Inbox deduplication
        var eventId = Guid.NewGuid();
        var syncEvents = new[] { new { EventId = eventId, BranchId = branchAId, DeviceIdentifier = "POS-TERM-1", EventType = "SaleCompleted.v1", SequenceNumber = 1L } };
        var sync1 = await (await client.PostAsJsonAsync("/api/v1/sync/push", syncEvents)).Content.ReadFromJsonAsync<SyncPushResult>();
        var sync2 = await (await client.PostAsJsonAsync("/api/v1/sync/push", syncEvents)).Content.ReadFromJsonAsync<SyncPushResult>();
        Assert.Equal(1, sync1!.Accepted);
        Assert.Equal(0, sync1.DuplicatesSkipped);
        Assert.Equal(0, sync2!.Accepted);
        Assert.Equal(1, sync2.DuplicatesSkipped);
    }
}

