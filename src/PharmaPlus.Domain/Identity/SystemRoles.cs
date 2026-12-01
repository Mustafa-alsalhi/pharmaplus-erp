namespace PharmaPlus.Domain.Identity;

public static class SystemRoles
{
    public const string PlatformSuperAdmin = "PlatformSuperAdmin";
    public const string PharmacyOwner = "PharmacyOwner";
    public const string GeneralManager = "GeneralManager";
    public const string BranchManager = "BranchManager";
    public const string Pharmacist = "Pharmacist";
    public const string Cashier = "Cashier";
    public const string InventoryManager = "InventoryManager";
    public const string PurchasingOfficer = "PurchasingOfficer";
    public const string Accountant = "Accountant";
    public const string Auditor = "Auditor";

    public static IReadOnlyList<(string Name, string DisplayEn, string DisplayAr, string[] Permissions)> All { get; } =
    [
        (PlatformSuperAdmin, "Platform Super Admin", "مدير المنصة العام",
            Identity.Permissions.All.Select(p => p.Code).ToArray()),

        (PharmacyOwner, "Pharmacy Owner", "مالك الصيدلية",
            Identity.Permissions.All.Select(p => p.Code).ToArray()),

        (GeneralManager, "General Manager", "المدير العام",
            Identity.Permissions.All.Select(p => p.Code).ToArray()),

        (BranchManager, "Branch Manager", "مدير الفرع",
        [
            Identity.Permissions.MedicinesView, Identity.Permissions.MedicinesCreate, Identity.Permissions.MedicinesUpdate,
            Identity.Permissions.InventoryView, Identity.Permissions.InventoryAdjust, Identity.Permissions.InventoryTransfer,
            Identity.Permissions.SalesView, Identity.Permissions.SalesCreate, Identity.Permissions.SalesCancel, Identity.Permissions.SalesRefund,
            Identity.Permissions.PurchasesCreate, Identity.Permissions.PurchasesApprove,
            Identity.Permissions.AccountingView, Identity.Permissions.ReportsView,
            Identity.Permissions.UsersManage, Identity.Permissions.BranchesManage
        ]),

        (Pharmacist, "Pharmacist", "صيدلي",
        [
            Identity.Permissions.MedicinesView,
            Identity.Permissions.InventoryView,
            Identity.Permissions.SalesView, Identity.Permissions.SalesCreate, Identity.Permissions.SalesRefund
        ]),

        (Cashier, "Cashier", "أمين صندوق",
        [
            Identity.Permissions.MedicinesView,
            Identity.Permissions.InventoryView,
            Identity.Permissions.SalesView, Identity.Permissions.SalesCreate
        ]),

        (InventoryManager, "Inventory Manager", "مدير المخزون",
        [
            Identity.Permissions.MedicinesView, Identity.Permissions.MedicinesCreate, Identity.Permissions.MedicinesUpdate,
            Identity.Permissions.InventoryView, Identity.Permissions.InventoryAdjust, Identity.Permissions.InventoryTransfer,
            Identity.Permissions.PurchasesCreate, Identity.Permissions.ReportsView
        ]),

        (PurchasingOfficer, "Purchasing Officer", "مسؤول المشتريات",
        [
            Identity.Permissions.MedicinesView,
            Identity.Permissions.InventoryView,
            Identity.Permissions.PurchasesCreate, Identity.Permissions.PurchasesApprove,
            Identity.Permissions.ReportsView
        ]),

        (Accountant, "Accountant", "محاسب",
        [
            Identity.Permissions.SalesView,
            Identity.Permissions.AccountingView, Identity.Permissions.AccountingPost,
            Identity.Permissions.ReportsView
        ]),

        (Auditor, "Auditor", "مدقق مالي",
        [
            Identity.Permissions.MedicinesView,
            Identity.Permissions.InventoryView,
            Identity.Permissions.SalesView,
            Identity.Permissions.AccountingView,
            Identity.Permissions.ReportsView
        ])
    ];
}

