using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using PharmaPlus.Domain.Identity;
using PharmaPlus.Domain.Organizations;
using PharmaPlus.Infrastructure.Identity;
using PharmaPlus.Infrastructure.Persistence;
using PharmaPlus.Infrastructure.Persistence.Seed;

namespace PharmaPlus.IntegrationTests;

public sealed class TenantIsolationAndAuthTests : IClassFixture<TenantIsolationAndAuthTests.PharmaPlusTestFactory>
{
    private readonly PharmaPlusTestFactory _factory;

    public TenantIsolationAndAuthTests(PharmaPlusTestFactory factory)
    {
        _factory = factory;
    }

    public sealed class PharmaPlusTestFactory : WebApplicationFactory<Program>
    {
        private readonly string _dbName = $"PharmaPlusTest_{Guid.NewGuid()}";

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Development");
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<Microsoft.EntityFrameworkCore.Infrastructure.IDbContextOptionsConfiguration<PharmaPlusDbContext>>();
                services.RemoveAll<DbContextOptions<PharmaPlusDbContext>>();
                services.AddDbContext<PharmaPlusDbContext>(options =>
                    options.UseInMemoryDatabase(_dbName));
            });
        }

        public async Task<(Guid TenantAId, Guid BranchAId, Guid TenantBId, Guid BranchBId)> SeedTwoTenantsAsync()
        {
            using var scope = Services.CreateScope();
            var sp = scope.ServiceProvider;
            var db = sp.GetRequiredService<PharmaPlusDbContext>();
            var userManager = sp.GetRequiredService<UserManager<ApplicationUser>>();

            await DatabaseSeeder.SeedSystemRolesAndPermissionsAsync(sp);

            var existingA = await db.Tenants.IgnoreQueryFilters().FirstOrDefaultAsync(t => t.Code == "TENANT-A");
            if (existingA is not null)
            {
                var existingB = await db.Tenants.IgnoreQueryFilters().FirstAsync(t => t.Code == "TENANT-B");
                var bA = await db.Branches.IgnoreQueryFilters().FirstAsync(b => b.TenantId == existingA.Id);
                var bB = await db.Branches.IgnoreQueryFilters().FirstAsync(b => b.TenantId == existingB.Id);
                return (existingA.Id, bA.Id, existingB.Id, bB.Id);
            }

            var tenantA = new Tenant("TENANT-A", "Pharmacy A", "صيدلية أ");
            var branchA = new Branch(tenantA.Id, "BR-A1", "Branch A1", "فرع أ1", true);

            var tenantB = new Tenant("TENANT-B", "Pharmacy B", "صيدلية ب");
            var branchB = new Branch(tenantB.Id, "BR-B1", "Branch B1", "فرع ب1", true);

            db.Tenants.AddRange(tenantA, tenantB);
            db.Branches.AddRange(branchA, branchB);
            await db.SaveChangesAsync();

            var ownerA = new ApplicationUser
            {
                UserName = "ownerA@test.local",
                Email = "ownerA@test.local",
                EmailConfirmed = true,
                TenantId = tenantA.Id,
                DefaultBranchId = branchA.Id,
                FullNameEn = "Owner A",
                FullNameAr = "مالك أ",
                IsActive = true
            };
            await userManager.CreateAsync(ownerA, "Test@1234!");
            await userManager.AddToRoleAsync(ownerA, SystemRoles.PharmacyOwner);

            var cashierA = new ApplicationUser
            {
                UserName = "cashierA@test.local",
                Email = "cashierA@test.local",
                EmailConfirmed = true,
                TenantId = tenantA.Id,
                DefaultBranchId = branchA.Id,
                FullNameEn = "Cashier A",
                FullNameAr = "كاشير أ",
                IsActive = true
            };
            await userManager.CreateAsync(cashierA, "Test@1234!");
            await userManager.AddToRoleAsync(cashierA, SystemRoles.Cashier);

            var ownerB = new ApplicationUser
            {
                UserName = "ownerB@test.local",
                Email = "ownerB@test.local",
                EmailConfirmed = true,
                TenantId = tenantB.Id,
                DefaultBranchId = branchB.Id,
                FullNameEn = "Owner B",
                FullNameAr = "مالك ب",
                IsActive = true
            };
            await userManager.CreateAsync(ownerB, "Test@1234!");
            await userManager.AddToRoleAsync(ownerB, SystemRoles.PharmacyOwner);

            return (tenantA.Id, branchA.Id, tenantB.Id, branchB.Id);
        }
    }

    private sealed record LoginResult(string AccessToken, string RefreshToken, Guid? TenantId);
    private sealed record BranchDto(Guid Id, Guid TenantId, string Code);

    private async Task<LoginResult> LoginAsync(HttpClient client, string email, string password)
    {
        var resp = await client.PostAsJsonAsync("/api/v1/auth/login", new { Email = email, Password = password });
        resp.EnsureSuccessStatusCode();
        return (await resp.Content.ReadFromJsonAsync<LoginResult>())!;
    }

    [Fact]
    public async Task Login_And_RefreshTokenRotation_DetectsReuse()
    {
        await _factory.SeedTwoTenantsAsync();
        var client = _factory.CreateClient();

        var login = await LoginAsync(client, "ownerA@test.local", "Test@1234!");
        Assert.False(string.IsNullOrWhiteSpace(login.AccessToken));
        Assert.False(string.IsNullOrWhiteSpace(login.RefreshToken));

        // Rotate refresh token
        var refreshResp = await client.PostAsJsonAsync("/api/v1/auth/refresh", new { RefreshToken = login.RefreshToken });
        Assert.Equal(HttpStatusCode.OK, refreshResp.StatusCode);
        var rotated = (await refreshResp.Content.ReadFromJsonAsync<LoginResult>())!;
        Assert.NotEqual(login.RefreshToken, rotated.RefreshToken);

        // Reuse of old refresh token must fail with 401 and revoke active session
        var reuseResp = await client.PostAsJsonAsync("/api/v1/auth/refresh", new { RefreshToken = login.RefreshToken });
        Assert.Equal(HttpStatusCode.Unauthorized, reuseResp.StatusCode);

        // Even the rotated token is now revoked because reuse was detected
        var afterReuseResp = await client.PostAsJsonAsync("/api/v1/auth/refresh", new { RefreshToken = rotated.RefreshToken });
        Assert.Equal(HttpStatusCode.Unauthorized, afterReuseResp.StatusCode);
    }

    [Fact]
    public async Task Cashier_Without_BranchesManage_Permission_Gets_Forbidden()
    {
        await _factory.SeedTwoTenantsAsync();
        var client = _factory.CreateClient();

        var cashierLogin = await LoginAsync(client, "cashierA@test.local", "Test@1234!");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", cashierLogin.AccessToken);

        var resp = await client.GetAsync("/api/v1/branches");
        Assert.Equal(HttpStatusCode.Forbidden, resp.StatusCode);
    }

    [Fact]
    public async Task TenantA_Cannot_View_Or_Access_TenantB_Branches()
    {
        var (tenantAId, branchAId, _, branchBId) = await _factory.SeedTwoTenantsAsync();
        var client = _factory.CreateClient();

        var ownerALogin = await LoginAsync(client, "ownerA@test.local", "Test@1234!");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", ownerALogin.AccessToken);

        // List branches returns only Tenant A branches
        var listResp = await client.GetAsync("/api/v1/branches");
        Assert.Equal(HttpStatusCode.OK, listResp.StatusCode);
        var branches = await listResp.Content.ReadFromJsonAsync<List<BranchDto>>();
        Assert.NotNull(branches);
        Assert.All(branches, b => Assert.Equal(tenantAId, b.TenantId));
        Assert.Contains(branches, b => b.Id == branchAId);
        Assert.DoesNotContain(branches, b => b.Id == branchBId);

        // Direct access to Tenant B's branch ID is blocked (404 Not Found)
        var crossTenantResp = await client.GetAsync($"/api/v1/branches/{branchBId}");
        Assert.Equal(HttpStatusCode.NotFound, crossTenantResp.StatusCode);
    }
}

