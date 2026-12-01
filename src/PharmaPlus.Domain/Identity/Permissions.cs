namespace PharmaPlus.Domain.Identity;

public static class Permissions
{
    public const string MedicinesView = "medicines.view";
    public const string MedicinesCreate = "medicines.create";
    public const string MedicinesUpdate = "medicines.update";
    public const string MedicinesDelete = "medicines.delete";

    public const string InventoryView = "inventory.view";
    public const string InventoryAdjust = "inventory.adjust";
    public const string InventoryTransfer = "inventory.transfer";

    public const string SalesView = "sales.view";
    public const string SalesCreate = "sales.create";
    public const string SalesCancel = "sales.cancel";
    public const string SalesRefund = "sales.refund";

    public const string PurchasesCreate = "purchases.create";
    public const string PurchasesApprove = "purchases.approve";

    public const string AccountingView = "accounting.view";
    public const string AccountingPost = "accounting.post";

    public const string ReportsView = "reports.view";
    public const string UsersManage = "users.manage";
    public const string BranchesManage = "branches.manage";
    public const string SettingsManage = "settings.manage";

    public static IReadOnlyList<(string Code, string Module, string DescEn, string DescAr)> All { get; } =
    [
        (MedicinesView, "Medicines", "View medicines catalog", "عرض دليل الأدوية"),
        (MedicinesCreate, "Medicines", "Create medicines", "إضافة أدوية"),
        (MedicinesUpdate, "Medicines", "Update medicines", "تعديل الأدوية"),
        (MedicinesDelete, "Medicines", "Delete medicines", "حذف الأدوية"),

        (InventoryView, "Inventory", "View inventory and batches", "عرض المخزون والتشغيلات"),
        (InventoryAdjust, "Inventory", "Adjust inventory quantities", "تسوية كميات المخزون"),
        (InventoryTransfer, "Inventory", "Transfer stock between branches", "تحويل المخزون بين الفروع"),

        (SalesView, "Sales", "View sales invoices", "عرض فواتير المبيعات"),
        (SalesCreate, "Sales", "Create POS and sales invoices", "إنشاء فواتير المبيعات ونقطة البيع"),
        (SalesCancel, "Sales", "Cancel sales", "إلغاء المبيعات"),
        (SalesRefund, "Sales", "Process sales refunds and returns", "معالجة مرتجعات المبيعات"),

        (PurchasesCreate, "Purchasing", "Create purchase orders and receipts", "إنشاء أوامر الشراء واستلام البضائع"),
        (PurchasesApprove, "Purchasing", "Approve purchase orders", "اعتماد أوامر الشراء"),

        (AccountingView, "Accounting", "View chart of accounts and ledger", "عرض شجرة الحسابات ودفتر الأستاذ"),
        (AccountingPost, "Accounting", "Post journal entries and close periods", "ترحيل القيود المحاسبية وإغلاق الفترات"),

        (ReportsView, "Reporting", "View operational and financial reports", "عرض التقارير التشغيلية والمالية"),
        (UsersManage, "Identity", "Manage users, roles, and permissions", "إدارة المستخدمين والأدوار والصلاحيات"),
        (BranchesManage, "Organizations", "Manage branches, warehouses, and devices", "إدارة الفروع والمستودعات والأجهزة"),
        (SettingsManage, "Settings", "Manage organization and system settings", "إدارة إعدادات المنشأة والنظام")
    ];
}

