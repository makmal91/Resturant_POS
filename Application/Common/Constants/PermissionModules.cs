namespace POSSystem.Application.Common.Constants;

public static class PermissionModules
{
    public const string Categories = "Categories";
    public const string SubCategories = "SubCategories";
    public const string Brands = "Brands";
    public const string MedicineCompanies = "Medicine Companies";
    public const string MedicineGenerics = "Medicine Generics";
    public const string Products = "Products";
    public const string Units = "Units";
    public const string Menu = "Menu";
    public const string Orders = "Orders";
    public const string Inventory = "Inventory";
    public const string Reports = "Reports";
    public const string PosBilling = "POS Billing";
    // Management screens that sit under POS Billing but are granted separately.
    public const string PosTables = "POS Billing.Tables";
    public const string PosKitchen = "POS Billing.Kitchen";
    public const string Users = "Users";
    public const string Roles = "Roles";
    public const string Branches = "Branches";
    public const string Businesses = "Businesses";
    public const string Warehouses = "Warehouses";
    public const string Suppliers = "Suppliers";
    public const string Purchase = "Purchase";
    public const string Stock = "Stock";
    public const string OpeningStock = "Opening Stock";
    public const string Sales = "Sales";
    public const string Customers = "Customers";
    public const string Expenses = "Expenses";
    public const string CashFlow = "Cash Flow";
    public const string PartyLedger = "Party Ledger";
    public const string AccountLedger = "Account Ledger";
    public const string Dashboard = "Dashboard";
    public const string Variants = "Variants";
    public const string Barcodes = "Barcodes";
    public const string Sizes = "Sizes";
    public const string Colors = "Colors";
    public const string TaxRates = "Tax Rates";
    public const string ExpenseCategories = "Expense Categories";
    public const string Countries = "Countries";
    public const string Cities = "Cities";
    public const string StockTransfer = "Stock Transfer";
    public const string StockAdjustment = "Stock Adjustment";
    public const string SalesReports = "Sales Reports";
    public const string ProductWiseSalesReport = "Product Wise Sales Report";
    public const string PurchaseReports = "Purchase Reports";
    public const string StockReports = "Stock Reports";
    public const string CustomerOutstandingReport = "Customer Outstanding Report";
    public const string SupplierPayableReport = "Supplier Payable Report";
    public const string ProfitLossReport = "Profit & Loss Report";
    public const string TrialBalanceReport = "Trial Balance Report";
    public const string RegisterHistoryReport = "Register History Report";
    public const string CustomerReceivableAgingReport = "Customer Receivable Aging";
    public const string SupplierPayableAgingReport = "Supplier Payable Aging";
    public const string TableWiseSalesReport = "Table Wise Sales Report";
    public const string KitchenItemSalesReport = "Kitchen Item Sales Report";
    public const string WaiterWiseSalesReport = "Waiter Wise Sales Report";
    public const string ExpiryReport = "Expiry Report";
    public const string BatchStockReport = "Batch Stock Report";
    public const string FastMovingMedicinesReport = "Fast Moving Medicines Report";
    public const string SystemSettings = "System Settings";
    public const string CodeSequences = "Code Sequences";
    /// <summary>Who may use the AI Assistant. Each question it answers also needs that data's own permission.</summary>
    public const string AiAssistant = "AI Assistant";

    public static readonly IReadOnlyList<string> All =
    [
        Categories,
        SubCategories,
        Brands,
        MedicineCompanies,
        MedicineGenerics,
        Products,
        Units,
        Sizes,
        Colors,
        TaxRates,
        Variants,
        Barcodes,
        ExpenseCategories,
        Countries,
        Cities,
        Menu,
        Orders,
        Inventory,
        Reports,
        PosBilling,
        Users,
        Roles,
        Branches,
        Businesses,
        Warehouses,
        Suppliers,
        Purchase,
        Stock,
        OpeningStock,
        StockTransfer,
        StockAdjustment,
        Sales,
        Customers,
        Expenses,
        CashFlow,
        PartyLedger,
        AccountLedger,
        Dashboard,
        SalesReports,
        ProductWiseSalesReport,
        PurchaseReports,
        StockReports,
        CustomerOutstandingReport,
        SupplierPayableReport,
        ProfitLossReport,
        TrialBalanceReport,
        RegisterHistoryReport,
        CustomerReceivableAgingReport,
        SupplierPayableAgingReport,
        TableWiseSalesReport,
        KitchenItemSalesReport,
        WaiterWiseSalesReport,
        ExpiryReport,
        BatchStockReport,
        FastMovingMedicinesReport,
        SystemSettings,
        CodeSequences,
        AiAssistant,
    ];
}
