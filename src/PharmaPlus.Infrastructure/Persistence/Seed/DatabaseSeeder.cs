using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PharmaPlus.Domain.Accounting;
using PharmaPlus.Domain.CashManagement;
using PharmaPlus.Domain.Identity;
using PharmaPlus.Domain.Inventory;
using PharmaPlus.Domain.Medicines;
using PharmaPlus.Domain.Organizations;
using PharmaPlus.Domain.Purchasing;
using PharmaPlus.Domain.Sales;
using PharmaPlus.Infrastructure.Accounting;
using PharmaPlus.Infrastructure.Identity;

namespace PharmaPlus.Infrastructure.Persistence.Seed;

public static class DatabaseSeeder
{
    public static async Task SeedSystemRolesAndPermissionsAsync(
        IServiceProvider serviceProvider,
        CancellationToken ct = default)
    {
        var db = serviceProvider.GetRequiredService<PharmaPlusDbContext>();
        var roleManager = serviceProvider.GetRequiredService<RoleManager<ApplicationRole>>();

        // 1. Seed Permissions
        var existingPermissions = await db.Permissions.ToDictionaryAsync(p => p.Code, ct);
        foreach (var (code, module, descEn, descAr) in Permissions.All)
        {
            if (!existingPermissions.ContainsKey(code))
            {
                var permission = new Permission
                {
                    Code = code,
                    Module = module,
                    DescriptionEn = descEn,
                    DescriptionAr = descAr
                };
                db.Permissions.Add(permission);
                existingPermissions[code] = permission;
            }
        }

        await db.SaveChangesAsync(ct);

        // 2. Seed System Roles & RolePermissions
        foreach (var (roleName, displayEn, displayAr, rolePermissions) in SystemRoles.All)
        {
            var role = await roleManager.FindByNameAsync(roleName);
            if (role is null)
            {
                role = new ApplicationRole
                {
                    Name = roleName,
                    NormalizedName = roleName.ToUpperInvariant(),
                    DisplayNameEn = displayEn,
                    DisplayNameAr = displayAr,
                    IsSystemRole = true
                };
                await roleManager.CreateAsync(role);
            }

            var existingRolePermIds = await db.RolePermissions
                .Where(rp => rp.RoleId == role.Id)
                .Select(rp => rp.PermissionId)
                .ToHashSetAsync(ct);

            foreach (var permCode in rolePermissions)
            {
                if (existingPermissions.TryGetValue(permCode, out var perm) && !existingRolePermIds.Contains(perm.Id))
                {
                    db.RolePermissions.Add(new RolePermission
                    {
                        RoleId = role.Id,
                        PermissionId = perm.Id
                    });
                }
            }
        }

        await db.SaveChangesAsync(ct);
    }

    public static async Task SeedDevelopmentDemoAsync(
        IServiceProvider serviceProvider,
        CancellationToken ct = default)
    {
        var db = serviceProvider.GetRequiredService<PharmaPlusDbContext>();
        var userManager = serviceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var accountingService = serviceProvider.GetRequiredService<IAccountingPostingService>();

        // 1. Seed Platform Super Admin (Development only)
        const string superAdminEmail = "superadmin@pharmaplus.local";
        if (await userManager.FindByEmailAsync(superAdminEmail) is null)
        {
            var admin = new ApplicationUser
            {
                UserName = superAdminEmail,
                Email = superAdminEmail,
                EmailConfirmed = true,
                FullNameEn = "Platform Super Admin",
                FullNameAr = "مدير المنصة العام",
                PreferredLanguage = "en",
                IsActive = true
            };
            await userManager.CreateAsync(admin, "PharmaPlus@2026!");
            await userManager.AddToRoleAsync(admin, SystemRoles.PlatformSuperAdmin);
        }

        // 2. Ensure Demo Tenant (ALSHIFA) exists
        var tenant = await db.Tenants.IgnoreQueryFilters().FirstOrDefaultAsync(t => t.Code == "ALSHIFA", ct);
        Branch mainBranch;
        Warehouse mainWarehouse;

        if (tenant is null)
        {
            tenant = new Tenant("ALSHIFA", "Al-Shifa Pharmacy Group", "مجموعة صيدليات الشفاء", "USD", "YE");
            mainBranch = new Branch(tenant.Id, "MAIN", "Main Branch", "الفرع الرئيسي", isMainBranch: true);
            mainWarehouse = new Warehouse(tenant.Id, mainBranch.Id, "MAIN-WH", "Main Warehouse", "المستودع الرئيسي", isDefault: true);

            var branch2 = new Branch(tenant.Id, "BR02", "Al-Sabeen Branch", "فرع السبعين", isMainBranch: false);
            var wh2 = new Warehouse(tenant.Id, branch2.Id, "BR02-WH", "Al-Sabeen Warehouse", "مستودع السبعين", isDefault: true);

            db.Tenants.Add(tenant);
            db.Branches.AddRange(mainBranch, branch2);
            db.Warehouses.AddRange(mainWarehouse, wh2);
            await db.SaveChangesAsync(ct);
        }
        else
        {
            mainBranch = await db.Branches.IgnoreQueryFilters()
                .FirstAsync(b => b.TenantId == tenant.Id && b.IsMainBranch, ct);
            mainWarehouse = await db.Warehouses.IgnoreQueryFilters()
                .FirstAsync(w => w.TenantId == tenant.Id && w.BranchId == mainBranch.Id && w.IsDefault, ct);
        }

        // 3. Seed Demo Users
        await EnsureUserAsync(userManager, "owner@alshifa.local", "Dr. Ahmed Al-Shifa", "د. أحمد الشفاء", tenant.Id, mainBranch.Id, SystemRoles.PharmacyOwner);
        await EnsureUserAsync(userManager, "pharmacist@alshifa.local", "Dr. Sara Ali", "د. سارة علي", tenant.Id, mainBranch.Id, SystemRoles.Pharmacist);
        await EnsureUserAsync(userManager, "cashier@alshifa.local", "Omar Saleh", "عمر صالح", tenant.Id, mainBranch.Id, SystemRoles.Cashier);
        await EnsureUserAsync(userManager, "accountant@alshifa.local", "Khalid Mansour", "خالد منصور", tenant.Id, mainBranch.Id, SystemRoles.Accountant);

        // Skip catalog/inventory seeding if medicines already exist for ALSHIFA
        if (await db.Medicines.IgnoreQueryFilters().AnyAsync(m => m.TenantId == tenant.Id, ct))
            return;

        // 4. Seed Categories, Manufacturers, Units
        var catAnalg = new MedicineCategory(tenant.Id, "ANALG", "Analgesics", "مسكنات الألم");
        var catAntib = new MedicineCategory(tenant.Id, "ANTIB", "Antibiotics", "المضادات الحيوية");
        var catVitam = new MedicineCategory(tenant.Id, "VITAM", "Vitamins & Supplements", "الفيتامينات والمكملات");
        var catCardi = new MedicineCategory(tenant.Id, "CARDI", "Cardiovascular", "أدوية القلب والضغط");
        var catPedia = new MedicineCategory(tenant.Id, "PEDIA", "Pediatric Care", "رعاية الأطفال");
        db.MedicineCategories.AddRange(catAnalg, catAntib, catVitam, catCardi, catPedia);

        var mfgGsk = new Manufacturer(tenant.Id, "GSK", "GlaxoSmithKline", "جلاكسو سميث كلاين", "UK");
        var mfgJulphar = new Manufacturer(tenant.Id, "JULPHAR", "Julphar", "جلفار", "UAE");
        var mfgSpimaco = new Manufacturer(tenant.Id, "SPIMACO", "SPIMACO", "الدوائية سبيماكو", "KSA");
        db.Manufacturers.AddRange(mfgGsk, mfgJulphar, mfgSpimaco);

        var unitBox = new UnitOfMeasure(tenant.Id, "BOX", "Box", "علبة");
        var unitStrip = new UnitOfMeasure(tenant.Id, "STRIP", "Strip", "شريط");
        var unitBtl = new UnitOfMeasure(tenant.Id, "BTL", "Bottle", "عبوة");
        db.UnitsOfMeasure.AddRange(unitBox, unitStrip, unitBtl);

        // 5. Seed Realistic Medicines + Barcodes + Prices
        var medSeeds = new (
            string Sku, string Ar, string En, string Generic, Guid CatId, Guid MfgId, Guid UnitId,
            string Barcode, decimal Purchase, decimal Selling, decimal Reorder, bool Rx)[]
        {
            ("PAN-EXT-24", "بانادول إكسترا 24 قرص", "Panadol Extra 24 Tablets", "Paracetamol + Caffeine", catAnalg.Id, mfgGsk.Id, unitBox.Id, "628100100001", 1.80m, 2.50m, 15m, false),
            ("AUG-1000-14", "أوجمنتين 1 جم 14 قرص", "Augmentin 1g 14 Tablets", "Amoxicillin + Clavulanic Acid", catAntib.Id, mfgGsk.Id, unitBox.Id, "628100100002", 6.50m, 9.00m, 10m, true),
            ("AMOX-500-20", "أموكسيسيلين 500 ملغ 20 كبسولة", "Amoxicillin 500mg 20 Caps", "Amoxicillin", catAntib.Id, mfgJulphar.Id, unitBox.Id, "628100100003", 2.20m, 3.50m, 12m, true),
            ("VITC-1000-20", "فيتامين سي فوار 1000 ملغ", "Vitamin C 1000mg Effervescent", "Ascorbic Acid", catVitam.Id, mfgSpimaco.Id, unitBox.Id, "628100100004", 3.00m, 4.50m, 10m, false),
            ("CONC-5-30", "كونكور 5 ملغ 30 قرص", "Concor 5mg 30 Tablets", "Bisoprolol", catCardi.Id, mfgSpimaco.Id, unitBox.Id, "628100100005", 4.20m, 6.00m, 8m, true),
            ("PEDS-SYR-120", "شراب خافض حرارة للأطفال 120 مل", "Pediatric Paracetamol Syrup 120ml", "Paracetamol", catPedia.Id, mfgJulphar.Id, unitBtl.Id, "628100100006", 1.50m, 2.40m, 10m, false)
        };

        var createdMeds = new List<Medicine>();
        foreach (var m in medSeeds)
        {
            var med = new Medicine(tenant.Id, m.Sku, m.Ar, m.En, m.CatId, m.UnitId, m.Purchase, m.Selling);
            med.UpdateDetails(m.Ar, m.En, m.Generic, null, m.CatId, m.MfgId, m.Generic, null, null, null, 5m, m.Reorder, m.Rx, "Store below 25°C", null, ProductType.Medicine, true);
            med.SetPrimaryBarcode(m.Barcode);

            db.Medicines.Add(med);
            db.MedicineBarcodes.Add(new MedicineBarcode(tenant.Id, med.Id, m.UnitId, m.Barcode, isPrimary: true));
            db.ProductPrices.Add(new ProductPrice(tenant.Id, med.Id, null, m.UnitId, m.Purchase, m.Selling, m.Purchase * 1.15m));
            createdMeds.Add(med);
        }

        // 6. Seed Suppliers & Inventory Batches (with varied expiry dates for FEFO)
        var sup1 = new Supplier(tenant.Id, "SUP-01", "Al-Razi Medical Supplies", "الرازي للتوريدات الطبية", "+967-1-200100", "orders@alrazi.ye");
        var sup2 = new Supplier(tenant.Id, "SUP-02", "Gulf Pharma Distribution", "الخليج لتوزيع الأدوية", "+966-11-400200", "sales@gulfpharma.sa");
        db.Suppliers.AddRange(sup1, sup2);

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        decimal totalInitialInventoryCost = 0m;

        for (int i = 0; i < createdMeds.Count; i++)
        {
            var med = createdMeds[i];
            var batchEarly = new Batch(
                tenant.Id, mainBranch.Id, mainWarehouse.Id, med.Id,
                $"LOT-{med.SKU}-A", today.AddDays(i == 3 ? 25 : 60), 15m, med.PurchasePrice, med.SellingPrice, sup1.Id);
            var batchLate = new Batch(
                tenant.Id, mainBranch.Id, mainWarehouse.Id, med.Id,
                $"LOT-{med.SKU}-B", today.AddDays(240), 35m, med.PurchasePrice, med.SellingPrice, sup2.Id);

            db.Batches.AddRange(batchEarly, batchLate);

            db.InventoryTransactions.Add(new InventoryTransaction(
                tenant.Id, mainBranch.Id, mainWarehouse.Id, med.Id, batchEarly.Id,
                InventoryTransactionType.PurchaseReceipt, 15m, 15m, med.PurchasePrice,
                "InitialSeed", batchEarly.Id, null, "Opening demo stock (early expiry)"));
            db.InventoryTransactions.Add(new InventoryTransaction(
                tenant.Id, mainBranch.Id, mainWarehouse.Id, med.Id, batchLate.Id,
                InventoryTransactionType.PurchaseReceipt, 35m, 35m, med.PurchasePrice,
                "InitialSeed", batchLate.Id, null, "Opening demo stock (standard expiry)"));

            totalInitialInventoryCost += 50m * med.PurchasePrice;
        }

        sup1.IncreaseBalance(totalInitialInventoryCost * 0.30m);
        sup2.IncreaseBalance(totalInitialInventoryCost * 0.70m);

        // 7. Seed Cash Register & Standard Chart of Accounts + Opening Inventory Accounting Entry
        var register = new CashRegister(tenant.Id, mainBranch.Id, "POS-01", "Main Counter 1", "نقطة البيع الرئيسية 1");
        db.CashRegisters.Add(register);

        await db.SaveChangesAsync(ct);

        await accountingService.PostPurchaseReceiptAsync(
            tenant.Id, mainBranch.Id, mainWarehouse.Id, "SEED-OPENING", totalInitialInventoryCost, ct);

        await db.SaveChangesAsync(ct);
    }

    private static async Task EnsureUserAsync(
        UserManager<ApplicationUser> userManager,
        string email,
        string fullNameEn,
        string fullNameAr,
        Guid tenantId,
        Guid branchId,
        string roleName)
    {
        if (await userManager.FindByEmailAsync(email) is not null)
            return;

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            TenantId = tenantId,
            DefaultBranchId = branchId,
            FullNameEn = fullNameEn,
            FullNameAr = fullNameAr,
            PreferredLanguage = "ar",
            IsActive = true
        };

        await userManager.CreateAsync(user, "PharmaPlus@2026!");
        await userManager.AddToRoleAsync(user, roleName);
    }
}
