using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace POSSystem.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class initialmigration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Accounts_Branches_BranchId",
                table: "Accounts");

            migrationBuilder.DropTable(
                name: "CashFlowTransactions");

            migrationBuilder.DropIndex(
                name: "idx_table_branch_number",
                table: "Tables");

            migrationBuilder.DropIndex(
                name: "idx_accounts_branchid",
                table: "Accounts");

            migrationBuilder.DropIndex(
                name: "idx_accounts_business_branch",
                table: "Accounts");

            migrationBuilder.DropIndex(
                name: "idx_accounts_business_branch_name",
                table: "Accounts");

            migrationBuilder.DropIndex(
                name: "idx_accounts_businessid",
                table: "Accounts");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "Accounts");

            migrationBuilder.DropColumn(
                name: "BusinessId",
                table: "Accounts");

            migrationBuilder.RenameColumn(
                name: "CreatedDate",
                table: "Warehouses",
                newName: "CreatedAt");

            migrationBuilder.RenameColumn(
                name: "CreatedById",
                table: "Warehouses",
                newName: "CreatedBy");

            migrationBuilder.RenameColumn(
                name: "UpdatedDate",
                table: "Warehouses",
                newName: "UpdatedAt");

            migrationBuilder.RenameColumn(
                name: "ModifiedById",
                table: "Warehouses",
                newName: "UpdatedBy");

            migrationBuilder.RenameColumn(
                name: "CreatedDate",
                table: "Users",
                newName: "CreatedAt");

            migrationBuilder.RenameColumn(
                name: "CreatedById",
                table: "Users",
                newName: "CreatedBy");

            migrationBuilder.RenameColumn(
                name: "UpdatedDate",
                table: "Users",
                newName: "UpdatedAt");

            migrationBuilder.RenameColumn(
                name: "ModifiedById",
                table: "Users",
                newName: "UpdatedBy");

            migrationBuilder.RenameColumn(
                name: "CreatedDate",
                table: "Units",
                newName: "CreatedAt");

            migrationBuilder.RenameColumn(
                name: "CreatedById",
                table: "Units",
                newName: "CreatedBy");

            migrationBuilder.RenameColumn(
                name: "UpdatedDate",
                table: "Units",
                newName: "UpdatedAt");

            migrationBuilder.RenameColumn(
                name: "ModifiedById",
                table: "Units",
                newName: "UpdatedBy");

            migrationBuilder.RenameColumn(
                name: "ConversionFactor",
                table: "Units",
                newName: "DefaultConversionFactor");

            migrationBuilder.RenameColumn(
                name: "CreatedDate",
                table: "Tables",
                newName: "CreatedAt");

            migrationBuilder.RenameColumn(
                name: "CreatedById",
                table: "Tables",
                newName: "CreatedBy");

            migrationBuilder.RenameColumn(
                name: "UpdatedDate",
                table: "Tables",
                newName: "UpdatedAt");

            migrationBuilder.RenameColumn(
                name: "ModifiedById",
                table: "Tables",
                newName: "UpdatedBy");

            migrationBuilder.RenameColumn(
                name: "CreatedDate",
                table: "Suppliers",
                newName: "CreatedAt");

            migrationBuilder.RenameColumn(
                name: "CreatedById",
                table: "Suppliers",
                newName: "CreatedBy");

            migrationBuilder.RenameColumn(
                name: "UpdatedDate",
                table: "Suppliers",
                newName: "UpdatedAt");

            migrationBuilder.RenameColumn(
                name: "ModifiedById",
                table: "Suppliers",
                newName: "UpdatedBy");

            migrationBuilder.RenameColumn(
                name: "CreatedDate",
                table: "SubCategories",
                newName: "CreatedAt");

            migrationBuilder.RenameColumn(
                name: "CreatedById",
                table: "SubCategories",
                newName: "CreatedBy");

            migrationBuilder.RenameColumn(
                name: "UpdatedDate",
                table: "SubCategories",
                newName: "UpdatedAt");

            migrationBuilder.RenameColumn(
                name: "ModifiedById",
                table: "SubCategories",
                newName: "UpdatedBy");

            migrationBuilder.RenameColumn(
                name: "CreatedDate",
                table: "StockMovements",
                newName: "CreatedAt");

            migrationBuilder.RenameColumn(
                name: "CreatedById",
                table: "StockMovements",
                newName: "CreatedBy");

            migrationBuilder.RenameColumn(
                name: "UpdatedDate",
                table: "StockMovements",
                newName: "UpdatedAt");

            migrationBuilder.RenameColumn(
                name: "ModifiedById",
                table: "StockMovements",
                newName: "UpdatedBy");

            migrationBuilder.RenameColumn(
                name: "CreatedDate",
                table: "StockLedger",
                newName: "CreatedAt");

            migrationBuilder.RenameColumn(
                name: "CreatedById",
                table: "StockLedger",
                newName: "CreatedBy");

            migrationBuilder.RenameColumn(
                name: "UpdatedDate",
                table: "StockLedger",
                newName: "UpdatedAt");

            migrationBuilder.RenameColumn(
                name: "ModifiedById",
                table: "StockLedger",
                newName: "VoucherId");

            migrationBuilder.RenameColumn(
                name: "CreatedDate",
                table: "SaleInvoices",
                newName: "CreatedAt");

            migrationBuilder.RenameColumn(
                name: "CreatedById",
                table: "SaleInvoices",
                newName: "CreatedBy");

            migrationBuilder.RenameColumn(
                name: "UpdatedDate",
                table: "SaleInvoices",
                newName: "UpdatedAt");

            migrationBuilder.RenameColumn(
                name: "ModifiedById",
                table: "SaleInvoices",
                newName: "WaiterId");

            migrationBuilder.RenameColumn(
                name: "CreatedDate",
                table: "SaleInvoiceItems",
                newName: "CreatedAt");

            migrationBuilder.RenameColumn(
                name: "CreatedById",
                table: "SaleInvoiceItems",
                newName: "CreatedBy");

            migrationBuilder.RenameColumn(
                name: "UpdatedDate",
                table: "SaleInvoiceItems",
                newName: "UpdatedAt");

            migrationBuilder.RenameColumn(
                name: "ModifiedById",
                table: "SaleInvoiceItems",
                newName: "UpdatedBy");

            migrationBuilder.RenameColumn(
                name: "UpdatedDate",
                table: "Roles",
                newName: "UpdatedAt");

            migrationBuilder.RenameColumn(
                name: "CreatedDate",
                table: "Roles",
                newName: "CreatedAt");

            migrationBuilder.RenameColumn(
                name: "UpdatedDate",
                table: "RolePermissions",
                newName: "UpdatedAt");

            migrationBuilder.RenameColumn(
                name: "CreatedDate",
                table: "RolePermissions",
                newName: "CreatedAt");

            migrationBuilder.RenameColumn(
                name: "UpdatedDate",
                table: "RoleFormPermissions",
                newName: "UpdatedAt");

            migrationBuilder.RenameColumn(
                name: "CreatedDate",
                table: "RoleFormPermissions",
                newName: "CreatedAt");

            migrationBuilder.RenameColumn(
                name: "CreatedDate",
                table: "Recipes",
                newName: "CreatedAt");

            migrationBuilder.RenameColumn(
                name: "CreatedById",
                table: "Recipes",
                newName: "CreatedBy");

            migrationBuilder.RenameColumn(
                name: "UpdatedDate",
                table: "Recipes",
                newName: "UpdatedAt");

            migrationBuilder.RenameColumn(
                name: "ModifiedById",
                table: "Recipes",
                newName: "UpdatedBy");

            migrationBuilder.RenameColumn(
                name: "CreatedDate",
                table: "Purchases",
                newName: "CreatedAt");

            migrationBuilder.RenameColumn(
                name: "CreatedById",
                table: "Purchases",
                newName: "CreatedBy");

            migrationBuilder.RenameColumn(
                name: "UpdatedDate",
                table: "Purchases",
                newName: "UpdatedAt");

            migrationBuilder.RenameColumn(
                name: "ModifiedById",
                table: "Purchases",
                newName: "UpdatedBy");

            migrationBuilder.RenameColumn(
                name: "CreatedDate",
                table: "PurchaseItems",
                newName: "CreatedAt");

            migrationBuilder.RenameColumn(
                name: "CreatedById",
                table: "PurchaseItems",
                newName: "CreatedBy");

            migrationBuilder.RenameColumn(
                name: "UpdatedDate",
                table: "PurchaseItems",
                newName: "UpdatedAt");

            migrationBuilder.RenameColumn(
                name: "ModifiedById",
                table: "PurchaseItems",
                newName: "UpdatedBy");

            migrationBuilder.RenameColumn(
                name: "CreatedDate",
                table: "ProductVariants",
                newName: "CreatedAt");

            migrationBuilder.RenameColumn(
                name: "CreatedById",
                table: "ProductVariants",
                newName: "CreatedBy");

            migrationBuilder.RenameColumn(
                name: "UpdatedDate",
                table: "ProductVariants",
                newName: "UpdatedAt");

            migrationBuilder.RenameColumn(
                name: "ModifiedById",
                table: "ProductVariants",
                newName: "UpdatedBy");

            migrationBuilder.RenameColumn(
                name: "CreatedDate",
                table: "ProductUnits",
                newName: "CreatedAt");

            migrationBuilder.RenameColumn(
                name: "CreatedById",
                table: "ProductUnits",
                newName: "CreatedBy");

            migrationBuilder.RenameColumn(
                name: "UpdatedDate",
                table: "ProductUnits",
                newName: "UpdatedAt");

            migrationBuilder.RenameColumn(
                name: "ModifiedById",
                table: "ProductUnits",
                newName: "UpdatedBy");

            migrationBuilder.RenameColumn(
                name: "CreatedDate",
                table: "Products",
                newName: "CreatedAt");

            migrationBuilder.RenameColumn(
                name: "CreatedById",
                table: "Products",
                newName: "CreatedBy");

            migrationBuilder.RenameColumn(
                name: "UpdatedDate",
                table: "Products",
                newName: "UpdatedAt");

            migrationBuilder.RenameColumn(
                name: "ModifiedById",
                table: "Products",
                newName: "UpdatedBy");

            migrationBuilder.RenameColumn(
                name: "CreatedDate",
                table: "ProductImages",
                newName: "CreatedAt");

            migrationBuilder.RenameColumn(
                name: "CreatedById",
                table: "ProductImages",
                newName: "CreatedBy");

            migrationBuilder.RenameColumn(
                name: "UpdatedDate",
                table: "ProductImages",
                newName: "UpdatedAt");

            migrationBuilder.RenameColumn(
                name: "ModifiedById",
                table: "ProductImages",
                newName: "UpdatedBy");

            migrationBuilder.RenameColumn(
                name: "CreatedDate",
                table: "ProductBarcodes",
                newName: "CreatedAt");

            migrationBuilder.RenameColumn(
                name: "CreatedById",
                table: "ProductBarcodes",
                newName: "CreatedBy");

            migrationBuilder.RenameColumn(
                name: "UpdatedDate",
                table: "ProductBarcodes",
                newName: "UpdatedAt");

            migrationBuilder.RenameColumn(
                name: "ModifiedById",
                table: "ProductBarcodes",
                newName: "UpdatedBy");

            migrationBuilder.RenameColumn(
                name: "CreatedDate",
                table: "Payments",
                newName: "CreatedAt");

            migrationBuilder.RenameColumn(
                name: "CreatedById",
                table: "Payments",
                newName: "CreatedBy");

            migrationBuilder.RenameColumn(
                name: "UpdatedDate",
                table: "Payments",
                newName: "UpdatedAt");

            migrationBuilder.RenameColumn(
                name: "ModifiedById",
                table: "Payments",
                newName: "UpdatedBy");

            migrationBuilder.RenameColumn(
                name: "CreatedDate",
                table: "Orders",
                newName: "CreatedAt");

            migrationBuilder.RenameColumn(
                name: "CreatedById",
                table: "Orders",
                newName: "CreatedBy");

            migrationBuilder.RenameColumn(
                name: "UpdatedDate",
                table: "Orders",
                newName: "UpdatedAt");

            migrationBuilder.RenameColumn(
                name: "ModifiedById",
                table: "Orders",
                newName: "UpdatedBy");

            migrationBuilder.RenameColumn(
                name: "CreatedDate",
                table: "OrderItems",
                newName: "CreatedAt");

            migrationBuilder.RenameColumn(
                name: "CreatedById",
                table: "OrderItems",
                newName: "CreatedBy");

            migrationBuilder.RenameColumn(
                name: "UpdatedDate",
                table: "OrderItems",
                newName: "UpdatedAt");

            migrationBuilder.RenameColumn(
                name: "ModifiedById",
                table: "OrderItems",
                newName: "UpdatedBy");

            migrationBuilder.RenameColumn(
                name: "UpdatedDate",
                table: "Modules",
                newName: "UpdatedAt");

            migrationBuilder.RenameColumn(
                name: "CreatedDate",
                table: "Modules",
                newName: "CreatedAt");

            migrationBuilder.RenameColumn(
                name: "UpdatedDate",
                table: "ModuleForms",
                newName: "UpdatedAt");

            migrationBuilder.RenameColumn(
                name: "CreatedDate",
                table: "ModuleForms",
                newName: "CreatedAt");

            migrationBuilder.RenameColumn(
                name: "CreatedDate",
                table: "MenuItemVariants",
                newName: "CreatedAt");

            migrationBuilder.RenameColumn(
                name: "CreatedById",
                table: "MenuItemVariants",
                newName: "CreatedBy");

            migrationBuilder.RenameColumn(
                name: "UpdatedDate",
                table: "MenuItemVariants",
                newName: "UpdatedAt");

            migrationBuilder.RenameColumn(
                name: "ModifiedById",
                table: "MenuItemVariants",
                newName: "UpdatedBy");

            migrationBuilder.RenameColumn(
                name: "CreatedDate",
                table: "MenuItems",
                newName: "CreatedAt");

            migrationBuilder.RenameColumn(
                name: "CreatedById",
                table: "MenuItems",
                newName: "CreatedBy");

            migrationBuilder.RenameColumn(
                name: "UpdatedDate",
                table: "MenuItems",
                newName: "UpdatedAt");

            migrationBuilder.RenameColumn(
                name: "ModifiedById",
                table: "MenuItems",
                newName: "UpdatedBy");

            migrationBuilder.RenameColumn(
                name: "CreatedDate",
                table: "MenuItemAddons",
                newName: "CreatedAt");

            migrationBuilder.RenameColumn(
                name: "CreatedById",
                table: "MenuItemAddons",
                newName: "CreatedBy");

            migrationBuilder.RenameColumn(
                name: "UpdatedDate",
                table: "MenuItemAddons",
                newName: "UpdatedAt");

            migrationBuilder.RenameColumn(
                name: "ModifiedById",
                table: "MenuItemAddons",
                newName: "UpdatedBy");

            migrationBuilder.RenameColumn(
                name: "CreatedDate",
                table: "MenuCategories",
                newName: "CreatedAt");

            migrationBuilder.RenameColumn(
                name: "CreatedById",
                table: "MenuCategories",
                newName: "CreatedBy");

            migrationBuilder.RenameColumn(
                name: "UpdatedDate",
                table: "MenuCategories",
                newName: "UpdatedAt");

            migrationBuilder.RenameColumn(
                name: "ModifiedById",
                table: "MenuCategories",
                newName: "UpdatedBy");

            migrationBuilder.RenameColumn(
                name: "CreatedDate",
                table: "LowStockAlerts",
                newName: "CreatedAt");

            migrationBuilder.RenameColumn(
                name: "CreatedById",
                table: "LowStockAlerts",
                newName: "CreatedBy");

            migrationBuilder.RenameColumn(
                name: "UpdatedDate",
                table: "LowStockAlerts",
                newName: "UpdatedAt");

            migrationBuilder.RenameColumn(
                name: "ModifiedById",
                table: "LowStockAlerts",
                newName: "UpdatedBy");

            migrationBuilder.RenameColumn(
                name: "CreatedDate",
                table: "InventoryItems",
                newName: "CreatedAt");

            migrationBuilder.RenameColumn(
                name: "CreatedById",
                table: "InventoryItems",
                newName: "CreatedBy");

            migrationBuilder.RenameColumn(
                name: "UpdatedDate",
                table: "InventoryItems",
                newName: "UpdatedAt");

            migrationBuilder.RenameColumn(
                name: "ModifiedById",
                table: "InventoryItems",
                newName: "UpdatedBy");

            migrationBuilder.RenameColumn(
                name: "CreatedDate",
                table: "Expenses",
                newName: "CreatedAt");

            migrationBuilder.RenameColumn(
                name: "CreatedById",
                table: "Expenses",
                newName: "CreatedBy");

            migrationBuilder.RenameColumn(
                name: "UpdatedDate",
                table: "Expenses",
                newName: "UpdatedAt");

            migrationBuilder.RenameColumn(
                name: "ModifiedById",
                table: "Expenses",
                newName: "UpdatedBy");

            migrationBuilder.RenameColumn(
                name: "CreatedDate",
                table: "ExpenseCategories",
                newName: "CreatedAt");

            migrationBuilder.RenameColumn(
                name: "CreatedById",
                table: "ExpenseCategories",
                newName: "CreatedBy");

            migrationBuilder.RenameColumn(
                name: "UpdatedDate",
                table: "ExpenseCategories",
                newName: "UpdatedAt");

            migrationBuilder.RenameColumn(
                name: "ModifiedById",
                table: "ExpenseCategories",
                newName: "UpdatedBy");

            migrationBuilder.RenameColumn(
                name: "CreatedDate",
                table: "Customers",
                newName: "CreatedAt");

            migrationBuilder.RenameColumn(
                name: "CreatedById",
                table: "Customers",
                newName: "CreatedBy");

            migrationBuilder.RenameColumn(
                name: "UpdatedDate",
                table: "Customers",
                newName: "UpdatedAt");

            migrationBuilder.RenameColumn(
                name: "ModifiedById",
                table: "Customers",
                newName: "UpdatedBy");

            migrationBuilder.RenameColumn(
                name: "CreatedDate",
                table: "CashRegisters",
                newName: "CreatedAt");

            migrationBuilder.RenameColumn(
                name: "CreatedById",
                table: "CashRegisters",
                newName: "CreatedBy");

            migrationBuilder.RenameColumn(
                name: "UpdatedDate",
                table: "CashRegisters",
                newName: "UpdatedAt");

            migrationBuilder.RenameColumn(
                name: "ModifiedById",
                table: "CashRegisters",
                newName: "UpdatedBy");

            migrationBuilder.RenameColumn(
                name: "CreatedDate",
                table: "Businesses",
                newName: "CreatedAt");

            migrationBuilder.RenameColumn(
                name: "CreatedById",
                table: "Businesses",
                newName: "CreatedBy");

            migrationBuilder.RenameColumn(
                name: "UpdatedDate",
                table: "Businesses",
                newName: "UpdatedAt");

            migrationBuilder.RenameColumn(
                name: "ModifiedById",
                table: "Businesses",
                newName: "UpdatedBy");

            migrationBuilder.RenameColumn(
                name: "CreatedDate",
                table: "Brands",
                newName: "CreatedAt");

            migrationBuilder.RenameColumn(
                name: "CreatedById",
                table: "Brands",
                newName: "CreatedBy");

            migrationBuilder.RenameColumn(
                name: "UpdatedDate",
                table: "Brands",
                newName: "UpdatedAt");

            migrationBuilder.RenameColumn(
                name: "ModifiedById",
                table: "Brands",
                newName: "UpdatedBy");

            migrationBuilder.RenameColumn(
                name: "CreatedDate",
                table: "Branches",
                newName: "CreatedAt");

            migrationBuilder.RenameColumn(
                name: "CreatedById",
                table: "Branches",
                newName: "CreatedBy");

            migrationBuilder.RenameColumn(
                name: "UpdatedDate",
                table: "Branches",
                newName: "UpdatedAt");

            migrationBuilder.RenameColumn(
                name: "ModifiedById",
                table: "Branches",
                newName: "UpdatedBy");

            migrationBuilder.RenameColumn(
                name: "CreatedDate",
                table: "Accounts",
                newName: "CreatedAt");

            migrationBuilder.RenameColumn(
                name: "CreatedById",
                table: "Accounts",
                newName: "CreatedBy");

            migrationBuilder.RenameColumn(
                name: "UpdatedDate",
                table: "Accounts",
                newName: "UpdatedAt");

            migrationBuilder.RenameColumn(
                name: "ModifiedById",
                table: "Accounts",
                newName: "UpdatedBy");

            migrationBuilder.AlterColumn<int>(
                name: "CreatedBy",
                table: "Warehouses",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "CreatedBy",
                table: "Users",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Description",
                table: "Units",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(500)",
                oldMaxLength: 500);

            migrationBuilder.AlterColumn<int>(
                name: "CreatedBy",
                table: "Units",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AddColumn<int>(
                name: "BranchId",
                table: "Transactions",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<bool>(
                name: "IsActive",
                table: "Transactions",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsReversal",
                table: "Transactions",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<Guid>(
                name: "OriginalGroupId",
                table: "Transactions",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ReversalOfGroupId",
                table: "Transactions",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "CreatedBy",
                table: "Tables",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Name",
                table: "Tables",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AlterColumn<int>(
                name: "CreatedBy",
                table: "Suppliers",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AddColumn<int>(
                name: "AccountId",
                table: "Suppliers",
                type: "int",
                nullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "CreatedBy",
                table: "SubCategories",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "CreatedBy",
                table: "StockMovements",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "CreatedBy",
                table: "StockLedger",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AddColumn<int>(
                name: "UnitId",
                table: "StockLedger",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "UnitQuantity",
                table: "StockLedger",
                type: "decimal(18,4)",
                precision: 18,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "UpdatedBy",
                table: "StockLedger",
                type: "int",
                nullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "CreatedBy",
                table: "SaleInvoices",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsCreditSale",
                table: "SaleInvoices",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "SettlementStatus",
                table: "SaleInvoices",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "TableOrderId",
                table: "SaleInvoices",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "UpdatedBy",
                table: "SaleInvoices",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "WaiterName",
                table: "SaleInvoices",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "CreatedBy",
                table: "SaleInvoiceItems",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AddColumn<string>(
                name: "BatchNo",
                table: "SaleInvoiceItems",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ExpiryDate",
                table: "SaleInvoiceItems",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ProductBatchId",
                table: "SaleInvoiceItems",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "CreatedBy",
                table: "Roles",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "UpdatedBy",
                table: "Roles",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "CreatedBy",
                table: "RolePermissions",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "UpdatedBy",
                table: "RolePermissions",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "CreatedBy",
                table: "RoleFormPermissions",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "UpdatedBy",
                table: "RoleFormPermissions",
                type: "int",
                nullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "CreatedBy",
                table: "Recipes",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "CreatedBy",
                table: "Purchases",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsCreditPurchase",
                table: "Purchases",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<decimal>(
                name: "PaidAmount",
                table: "Purchases",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<int>(
                name: "SettlementStatus",
                table: "Purchases",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AlterColumn<int>(
                name: "CreatedBy",
                table: "PurchaseItems",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AddColumn<string>(
                name: "BatchNo",
                table: "PurchaseItems",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ExpiryDate",
                table: "PurchaseItems",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "MRP",
                table: "PurchaseItems",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "CreatedBy",
                table: "ProductVariants",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "CreatedBy",
                table: "ProductUnits",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsDefaultSaleUnit",
                table: "ProductUnits",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsPriceOverridden",
                table: "ProductUnits",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "UnitId",
                table: "ProductUnits",
                type: "int",
                nullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "CreatedBy",
                table: "Products",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AddColumn<int>(
                name: "BaseUnitId",
                table: "Products",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "CompanyId",
                table: "Products",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "GenericId",
                table: "Products",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "HasBatch",
                table: "Products",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "HasExpiry",
                table: "Products",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "HasRecipe",
                table: "Products",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsKitchenItem",
                table: "Products",
                type: "bit",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "KitchenSectionId",
                table: "Products",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "MRP",
                table: "Products",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PreparationTime",
                table: "Products",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ProductTypeId",
                table: "Products",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "UseAutoUnitPricing",
                table: "Products",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AlterColumn<int>(
                name: "CreatedBy",
                table: "ProductImages",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "CreatedBy",
                table: "ProductBarcodes",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "CreatedBy",
                table: "Payments",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "CreatedBy",
                table: "Orders",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "CreatedBy",
                table: "OrderItems",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AddColumn<int>(
                name: "CreatedBy",
                table: "Modules",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "UpdatedBy",
                table: "Modules",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "CreatedBy",
                table: "ModuleForms",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "UpdatedBy",
                table: "ModuleForms",
                type: "int",
                nullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "CreatedBy",
                table: "MenuItemVariants",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "CreatedBy",
                table: "MenuItems",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "CreatedBy",
                table: "MenuItemAddons",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "CreatedBy",
                table: "MenuCategories",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "CreatedBy",
                table: "LowStockAlerts",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "CreatedBy",
                table: "InventoryItems",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "CreatedBy",
                table: "Expenses",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "CreatedBy",
                table: "ExpenseCategories",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AddColumn<int>(
                name: "GlAccountId",
                table: "ExpenseCategories",
                type: "int",
                nullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "CreatedBy",
                table: "Customers",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AddColumn<int>(
                name: "AccountId",
                table: "Customers",
                type: "int",
                nullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "CreatedBy",
                table: "CashRegisters",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "CreatedBy",
                table: "Businesses",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "CreatedBy",
                table: "Brands",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "CreatedBy",
                table: "Branches",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AlterColumn<bool>(
                name: "IsDeleted",
                table: "Accounts",
                type: "bit",
                nullable: false,
                defaultValue: false,
                oldClrType: typeof(bool),
                oldType: "bit");

            migrationBuilder.AlterColumn<int>(
                name: "CreatedBy",
                table: "Accounts",
                type: "int",
                nullable: false,
                defaultValue: 1,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.CreateTable(
                name: "AdjustmentTypes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ExpenseAccountId = table.Column<int>(type: "int", nullable: false),
                    IncomeAccountId = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    BusinessId = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                    BranchId = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETUTCDATE()"),
                    CreatedBy = table.Column<int>(type: "int", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AdjustmentTypes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AdjustmentTypes_Accounts_ExpenseAccountId",
                        column: x => x.ExpenseAccountId,
                        principalTable: "Accounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AdjustmentTypes_Accounts_IncomeAccountId",
                        column: x => x.IncomeAccountId,
                        principalTable: "Accounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AdjustmentTypes_Branches_BranchId",
                        column: x => x.BranchId,
                        principalTable: "Branches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Colors",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    HexCode = table.Column<string>(type: "nvarchar(7)", maxLength: 7, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    BusinessId = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                    BranchId = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETUTCDATE()"),
                    CreatedBy = table.Column<int>(type: "int", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Colors", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Colors_Branches_BranchId",
                        column: x => x.BranchId,
                        principalTable: "Branches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "InvoicePayments",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Module = table.Column<int>(type: "int", nullable: false),
                    SaleInvoiceId = table.Column<int>(type: "int", nullable: true),
                    PurchaseId = table.Column<int>(type: "int", nullable: true),
                    CustomerId = table.Column<int>(type: "int", nullable: true),
                    SupplierId = table.Column<int>(type: "int", nullable: true),
                    PaymentType = table.Column<int>(type: "int", nullable: false),
                    PaymentCategory = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    PaymentDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ReferenceNo = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    IsReversed = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    OriginalPaymentId = table.Column<int>(type: "int", nullable: true),
                    ReversedBy = table.Column<int>(type: "int", nullable: true),
                    ReversedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeletedBy = table.Column<int>(type: "int", nullable: true),
                    BusinessId = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                    BranchId = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETUTCDATE()"),
                    CreatedBy = table.Column<int>(type: "int", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InvoicePayments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_InvoicePayments_Customers_CustomerId",
                        column: x => x.CustomerId,
                        principalTable: "Customers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_InvoicePayments_Purchases_PurchaseId",
                        column: x => x.PurchaseId,
                        principalTable: "Purchases",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_InvoicePayments_SaleInvoices_SaleInvoiceId",
                        column: x => x.SaleInvoiceId,
                        principalTable: "SaleInvoices",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_InvoicePayments_Suppliers_SupplierId",
                        column: x => x.SupplierId,
                        principalTable: "Suppliers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "JournalVouchers",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    VoucherNo = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    TransactionType = table.Column<int>(type: "int", nullable: false),
                    PaymentMethod = table.Column<int>(type: "int", nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    VoucherDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    GlGroupId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BusinessId = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                    BranchId = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETUTCDATE()"),
                    CreatedBy = table.Column<int>(type: "int", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_JournalVouchers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_JournalVouchers_Branches_BranchId",
                        column: x => x.BranchId,
                        principalTable: "Branches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "KitchenSections",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    DisplayOrder = table.Column<int>(type: "int", nullable: false),
                    BusinessId = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                    BranchId = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETUTCDATE()"),
                    CreatedBy = table.Column<int>(type: "int", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KitchenSections", x => x.Id);
                    table.ForeignKey(
                        name: "FK_KitchenSections_Branches_BranchId",
                        column: x => x.BranchId,
                        principalTable: "Branches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "MedicineCompanies",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    BusinessId = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                    BranchId = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETUTCDATE()"),
                    CreatedBy = table.Column<int>(type: "int", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MedicineCompanies", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MedicineCompanies_Branches_BranchId",
                        column: x => x.BranchId,
                        principalTable: "Branches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "MedicineGenerics",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    BusinessId = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                    BranchId = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETUTCDATE()"),
                    CreatedBy = table.Column<int>(type: "int", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MedicineGenerics", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MedicineGenerics_Branches_BranchId",
                        column: x => x.BranchId,
                        principalTable: "Branches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ModuleSettings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ModuleId = table.Column<int>(type: "int", nullable: false),
                    SettingKey = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    SettingValue = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    BranchId = table.Column<int>(type: "int", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ModuleSettings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ModuleSettings_Modules_ModuleId",
                        column: x => x.ModuleId,
                        principalTable: "Modules",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "OpeningStockVouchers",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    VoucherNo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    VoucherDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    WarehouseId = table.Column<int>(type: "int", nullable: false),
                    TotalAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    IsReversed = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    ReversedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ReversedBy = table.Column<int>(type: "int", nullable: true),
                    ReferenceVoucherId = table.Column<int>(type: "int", nullable: true),
                    ReversalVoucherId = table.Column<int>(type: "int", nullable: true),
                    BusinessId = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                    BranchId = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETUTCDATE()"),
                    CreatedBy = table.Column<int>(type: "int", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OpeningStockVouchers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OpeningStockVouchers_Branches_BranchId",
                        column: x => x.BranchId,
                        principalTable: "Branches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OpeningStockVouchers_OpeningStockVouchers_ReferenceVoucherId",
                        column: x => x.ReferenceVoucherId,
                        principalTable: "OpeningStockVouchers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OpeningStockVouchers_OpeningStockVouchers_ReversalVoucherId",
                        column: x => x.ReversalVoucherId,
                        principalTable: "OpeningStockVouchers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OpeningStockVouchers_Warehouses_WarehouseId",
                        column: x => x.WarehouseId,
                        principalTable: "Warehouses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PosRegisters",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    LinkedCashAccountId = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    IsDefault = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    BusinessId = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                    BranchId = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETUTCDATE()"),
                    CreatedBy = table.Column<int>(type: "int", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PosRegisters", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PosRegisters_Accounts_LinkedCashAccountId",
                        column: x => x.LinkedCashAccountId,
                        principalTable: "Accounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PosRegisters_Branches_BranchId",
                        column: x => x.BranchId,
                        principalTable: "Branches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProductBatches",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProductId = table.Column<int>(type: "int", nullable: false),
                    VariantId = table.Column<int>(type: "int", nullable: true),
                    WarehouseId = table.Column<int>(type: "int", nullable: false),
                    BatchNo = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ExpiryDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    PurchaseRate = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    SaleRate = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    Qty = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    BusinessId = table.Column<int>(type: "int", nullable: false),
                    BranchId = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETUTCDATE()"),
                    CreatedBy = table.Column<int>(type: "int", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductBatches", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProductBatches_ProductVariants_VariantId",
                        column: x => x.VariantId,
                        principalTable: "ProductVariants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProductBatches_Products_ProductId",
                        column: x => x.ProductId,
                        principalTable: "Products",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProductBatches_Warehouses_WarehouseId",
                        column: x => x.WarehouseId,
                        principalTable: "Warehouses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProductTypes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Code = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    AllowDirectSale = table.Column<bool>(type: "bit", nullable: false),
                    AllowPurchase = table.Column<bool>(type: "bit", nullable: false),
                    IsStockItem = table.Column<bool>(type: "bit", nullable: false),
                    IsRecipeRequired = table.Column<bool>(type: "bit", nullable: false),
                    IsBatchRequired = table.Column<bool>(type: "bit", nullable: false),
                    IsService = table.Column<bool>(type: "bit", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductTypes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Recipe",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProductId = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    BusinessId = table.Column<int>(type: "int", nullable: false),
                    BranchId = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Recipe", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Recipe_Products_ProductId",
                        column: x => x.ProductId,
                        principalTable: "Products",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Sizes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    BusinessId = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                    BranchId = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETUTCDATE()"),
                    CreatedBy = table.Column<int>(type: "int", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Sizes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Sizes_Branches_BranchId",
                        column: x => x.BranchId,
                        principalTable: "Branches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StockTransferVouchers",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TransferNo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    TransferDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    FromWarehouseId = table.Column<int>(type: "int", nullable: false),
                    ToWarehouseId = table.Column<int>(type: "int", nullable: false),
                    IsReversed = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    ReversedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ReversedBy = table.Column<int>(type: "int", nullable: true),
                    BusinessId = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                    BranchId = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETUTCDATE()"),
                    CreatedBy = table.Column<int>(type: "int", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StockTransferVouchers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StockTransferVouchers_Branches_BranchId",
                        column: x => x.BranchId,
                        principalTable: "Branches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StockTransferVouchers_Warehouses_FromWarehouseId",
                        column: x => x.FromWarehouseId,
                        principalTable: "Warehouses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StockTransferVouchers_Warehouses_ToWarehouseId",
                        column: x => x.ToWarehouseId,
                        principalTable: "Warehouses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TableOrders",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TableId = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    OpenTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CloseTime = table.Column<DateTime>(type: "datetime2", nullable: true),
                    GuestCount = table.Column<int>(type: "int", nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    WaiterId = table.Column<int>(type: "int", nullable: true),
                    WaiterName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    SplitFromOrderId = table.Column<int>(type: "int", nullable: true),
                    MergedIntoOrderId = table.Column<int>(type: "int", nullable: true),
                    SaleInvoiceId = table.Column<int>(type: "int", nullable: true),
                    BusinessId = table.Column<int>(type: "int", nullable: false),
                    BranchId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TableOrders", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TableOrders_TableOrders_MergedIntoOrderId",
                        column: x => x.MergedIntoOrderId,
                        principalTable: "TableOrders",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_TableOrders_TableOrders_SplitFromOrderId",
                        column: x => x.SplitFromOrderId,
                        principalTable: "TableOrders",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_TableOrders_Tables_TableId",
                        column: x => x.TableId,
                        principalTable: "Tables",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StockAdjustments",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AdjustmentNo = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    AdjustmentDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    WarehouseId = table.Column<int>(type: "int", nullable: false),
                    AdjustmentTypeId = table.Column<int>(type: "int", nullable: false),
                    Remarks = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    TotalAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    IsReversed = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    ReversedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ReversedBy = table.Column<int>(type: "int", nullable: true),
                    BusinessId = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                    BranchId = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETUTCDATE()"),
                    CreatedBy = table.Column<int>(type: "int", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StockAdjustments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StockAdjustments_AdjustmentTypes_AdjustmentTypeId",
                        column: x => x.AdjustmentTypeId,
                        principalTable: "AdjustmentTypes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StockAdjustments_Branches_BranchId",
                        column: x => x.BranchId,
                        principalTable: "Branches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StockAdjustments_Warehouses_WarehouseId",
                        column: x => x.WarehouseId,
                        principalTable: "Warehouses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PaymentAllocations",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    InvoicePaymentId = table.Column<int>(type: "int", nullable: false),
                    SaleInvoiceId = table.Column<int>(type: "int", nullable: true),
                    PurchaseId = table.Column<int>(type: "int", nullable: true),
                    AppliedAmount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    BusinessId = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                    BranchId = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETUTCDATE()"),
                    CreatedBy = table.Column<int>(type: "int", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PaymentAllocations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PaymentAllocations_InvoicePayments_InvoicePaymentId",
                        column: x => x.InvoicePaymentId,
                        principalTable: "InvoicePayments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_PaymentAllocations_Purchases_PurchaseId",
                        column: x => x.PurchaseId,
                        principalTable: "Purchases",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PaymentAllocations_SaleInvoices_SaleInvoiceId",
                        column: x => x.SaleInvoiceId,
                        principalTable: "SaleInvoices",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "OpeningStockVoucherLines",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    VoucherId = table.Column<int>(type: "int", nullable: false),
                    ProductId = table.Column<int>(type: "int", nullable: false),
                    VariantId = table.Column<int>(type: "int", nullable: true),
                    UnitId = table.Column<int>(type: "int", nullable: true),
                    UnitQuantity = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    ConversionFactor = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    Quantity = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    CostPrice = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    TotalAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    BatchNo = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ExpiryDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    MRP = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    BusinessId = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                    BranchId = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETUTCDATE()"),
                    CreatedBy = table.Column<int>(type: "int", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OpeningStockVoucherLines", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OpeningStockVoucherLines_OpeningStockVouchers_VoucherId",
                        column: x => x.VoucherId,
                        principalTable: "OpeningStockVouchers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_OpeningStockVoucherLines_ProductUnits_UnitId",
                        column: x => x.UnitId,
                        principalTable: "ProductUnits",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OpeningStockVoucherLines_ProductVariants_VariantId",
                        column: x => x.VariantId,
                        principalTable: "ProductVariants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OpeningStockVoucherLines_Products_ProductId",
                        column: x => x.ProductId,
                        principalTable: "Products",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RegisterSessions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PosRegisterId = table.Column<int>(type: "int", nullable: false),
                    SessionDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    OpeningBalance = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    IsOpeningOverride = table.Column<bool>(type: "bit", nullable: false),
                    OpeningOverrideReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    OpenedBy = table.Column<int>(type: "int", nullable: true),
                    OpenedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ExpectedClosing = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    PhysicalCash = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    Difference = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    TotalCashSales = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    TotalExpensesCash = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    TotalCashIn = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    TotalCashOut = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    TotalAdjustments = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    IsClosed = table.Column<bool>(type: "bit", nullable: false),
                    ClosedBy = table.Column<int>(type: "int", nullable: true),
                    ClosedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CloseMismatchReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    BusinessId = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                    BranchId = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETUTCDATE()"),
                    CreatedBy = table.Column<int>(type: "int", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RegisterSessions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RegisterSessions_PosRegisters_PosRegisterId",
                        column: x => x.PosRegisterId,
                        principalTable: "PosRegisters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RecipeDetails",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RecipeId = table.Column<int>(type: "int", nullable: false),
                    RawMaterialProductId = table.Column<int>(type: "int", nullable: false),
                    Quantity = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    UnitId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RecipeDetails", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RecipeDetails_ProductUnits_UnitId",
                        column: x => x.UnitId,
                        principalTable: "ProductUnits",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RecipeDetails_Products_RawMaterialProductId",
                        column: x => x.RawMaterialProductId,
                        principalTable: "Products",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RecipeDetails_Recipe_RecipeId",
                        column: x => x.RecipeId,
                        principalTable: "Recipe",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "StockTransferVoucherLines",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    VoucherId = table.Column<int>(type: "int", nullable: false),
                    ProductId = table.Column<int>(type: "int", nullable: false),
                    VariantId = table.Column<int>(type: "int", nullable: true),
                    UnitId = table.Column<int>(type: "int", nullable: true),
                    UnitQuantity = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    ConversionFactor = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    Quantity = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    BusinessId = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                    BranchId = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETUTCDATE()"),
                    CreatedBy = table.Column<int>(type: "int", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StockTransferVoucherLines", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StockTransferVoucherLines_ProductUnits_UnitId",
                        column: x => x.UnitId,
                        principalTable: "ProductUnits",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StockTransferVoucherLines_ProductVariants_VariantId",
                        column: x => x.VariantId,
                        principalTable: "ProductVariants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StockTransferVoucherLines_Products_ProductId",
                        column: x => x.ProductId,
                        principalTable: "Products",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StockTransferVoucherLines_StockTransferVouchers_VoucherId",
                        column: x => x.VoucherId,
                        principalTable: "StockTransferVouchers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "KitchenOrders",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OrderId = table.Column<int>(type: "int", nullable: true),
                    TableOrderId = table.Column<int>(type: "int", nullable: true),
                    TicketNo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETUTCDATE()"),
                    BusinessId = table.Column<int>(type: "int", nullable: false),
                    BranchId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KitchenOrders", x => x.Id);
                    table.ForeignKey(
                        name: "FK_KitchenOrders_SaleInvoices_OrderId",
                        column: x => x.OrderId,
                        principalTable: "SaleInvoices",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_KitchenOrders_TableOrders_TableOrderId",
                        column: x => x.TableOrderId,
                        principalTable: "TableOrders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TableOrderItems",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TableOrderId = table.Column<int>(type: "int", nullable: false),
                    ProductId = table.Column<int>(type: "int", nullable: false),
                    VariantId = table.Column<int>(type: "int", nullable: true),
                    UnitId = table.Column<int>(type: "int", nullable: true),
                    Qty = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    UnitPrice = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    DiscountAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    TaxPercent = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    LineTotal = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    ItemNote = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TableOrderItems", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TableOrderItems_ProductUnits_UnitId",
                        column: x => x.UnitId,
                        principalTable: "ProductUnits",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TableOrderItems_ProductVariants_VariantId",
                        column: x => x.VariantId,
                        principalTable: "ProductVariants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TableOrderItems_Products_ProductId",
                        column: x => x.ProductId,
                        principalTable: "Products",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TableOrderItems_TableOrders_TableOrderId",
                        column: x => x.TableOrderId,
                        principalTable: "TableOrders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "StockAdjustmentDetails",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StockAdjustmentId = table.Column<int>(type: "int", nullable: false),
                    ProductId = table.Column<int>(type: "int", nullable: false),
                    VariantId = table.Column<int>(type: "int", nullable: true),
                    UnitId = table.Column<int>(type: "int", nullable: false),
                    UnitQuantity = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    ConversionFactor = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    BaseQuantity = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    CostPrice = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    TotalCost = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    BusinessId = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                    BranchId = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETUTCDATE()"),
                    CreatedBy = table.Column<int>(type: "int", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StockAdjustmentDetails", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StockAdjustmentDetails_ProductUnits_UnitId",
                        column: x => x.UnitId,
                        principalTable: "ProductUnits",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StockAdjustmentDetails_ProductVariants_VariantId",
                        column: x => x.VariantId,
                        principalTable: "ProductVariants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StockAdjustmentDetails_Products_ProductId",
                        column: x => x.ProductId,
                        principalTable: "Products",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StockAdjustmentDetails_StockAdjustments_StockAdjustmentId",
                        column: x => x.StockAdjustmentId,
                        principalTable: "StockAdjustments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "KitchenOrderItems",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    KitchenOrderId = table.Column<int>(type: "int", nullable: false),
                    ProductId = table.Column<int>(type: "int", nullable: false),
                    Qty = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KitchenOrderItems", x => x.Id);
                    table.ForeignKey(
                        name: "FK_KitchenOrderItems_KitchenOrders_KitchenOrderId",
                        column: x => x.KitchenOrderId,
                        principalTable: "KitchenOrders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_KitchenOrderItems_Products_ProductId",
                        column: x => x.ProductId,
                        principalTable: "Products",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.UpdateData(
                table: "Branches",
                keyColumn: "Id",
                keyValue: 1,
                column: "CreatedAt",
                value: new DateTime(2026, 12, 15, 15, 0, 37, 411, DateTimeKind.Utc).AddTicks(685));

            migrationBuilder.UpdateData(
                table: "Businesses",
                keyColumn: "Id",
                keyValue: 1,
                column: "CreatedAt",
                value: new DateTime(2026, 12, 15, 15, 0, 37, 410, DateTimeKind.Utc).AddTicks(9793));

            migrationBuilder.UpdateData(
                table: "Roles",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "CreatedBy", "UpdatedBy" },
                values: new object[] { 1, null });

            migrationBuilder.UpdateData(
                table: "Roles",
                keyColumn: "Id",
                keyValue: 2,
                columns: new[] { "CreatedBy", "UpdatedBy" },
                values: new object[] { 1, null });

            migrationBuilder.UpdateData(
                table: "Roles",
                keyColumn: "Id",
                keyValue: 3,
                columns: new[] { "CreatedBy", "UpdatedBy" },
                values: new object[] { 1, null });

            migrationBuilder.UpdateData(
                table: "Roles",
                keyColumn: "Id",
                keyValue: 4,
                columns: new[] { "CreatedBy", "UpdatedBy" },
                values: new object[] { 1, null });

            migrationBuilder.UpdateData(
                table: "Roles",
                keyColumn: "Id",
                keyValue: 5,
                columns: new[] { "CreatedBy", "UpdatedBy" },
                values: new object[] { 1, null });

            migrationBuilder.CreateIndex(
                name: "idx_transactions_branch_account_active",
                table: "Transactions",
                columns: new[] { "BranchId", "AccountId", "IsActive" });

            migrationBuilder.CreateIndex(
                name: "idx_transactions_branchid",
                table: "Transactions",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "idx_table_branch_number",
                table: "Tables",
                columns: new[] { "BranchId", "TableNumber" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "idx_supplier_accountid",
                table: "Suppliers",
                column: "AccountId");

            migrationBuilder.CreateIndex(
                name: "idx_ledger_voucher_type",
                table: "StockLedger",
                columns: new[] { "VoucherId", "Type" });

            migrationBuilder.CreateIndex(
                name: "IX_StockLedger_UnitId",
                table: "StockLedger",
                column: "UnitId");

            migrationBuilder.CreateIndex(
                name: "IX_SaleInvoices_TableOrderId",
                table: "SaleInvoices",
                column: "TableOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_SaleInvoices_WaiterId",
                table: "SaleInvoices",
                column: "WaiterId");

            migrationBuilder.CreateIndex(
                name: "IX_SaleInvoiceItems_ProductBatchId",
                table: "SaleInvoiceItems",
                column: "ProductBatchId");

            migrationBuilder.CreateIndex(
                name: "idx_productunit_unit_id",
                table: "ProductUnits",
                column: "UnitId");

            migrationBuilder.CreateIndex(
                name: "idx_product_base_unit_id",
                table: "Products",
                column: "BaseUnitId");

            migrationBuilder.CreateIndex(
                name: "idx_product_kitchen_section_id",
                table: "Products",
                column: "KitchenSectionId");

            migrationBuilder.CreateIndex(
                name: "IX_Products_CompanyId",
                table: "Products",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_Products_GenericId",
                table: "Products",
                column: "GenericId");

            migrationBuilder.CreateIndex(
                name: "IX_Products_ProductTypeId",
                table: "Products",
                column: "ProductTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_ExpenseCategories_GlAccountId",
                table: "ExpenseCategories",
                column: "GlAccountId");

            migrationBuilder.CreateIndex(
                name: "idx_customer_accountid",
                table: "Customers",
                column: "AccountId");

            migrationBuilder.CreateIndex(
                name: "idx_accounts_name",
                table: "Accounts",
                column: "Name",
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "idx_adjustmenttypes_branchid",
                table: "AdjustmentTypes",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "idx_adjustmenttypes_business_branch",
                table: "AdjustmentTypes",
                columns: new[] { "BusinessId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "idx_adjustmenttypes_businessid",
                table: "AdjustmentTypes",
                column: "BusinessId");

            migrationBuilder.CreateIndex(
                name: "IX_AdjustmentTypes_BusinessId_BranchId_Name",
                table: "AdjustmentTypes",
                columns: new[] { "BusinessId", "BranchId", "Name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AdjustmentTypes_ExpenseAccountId",
                table: "AdjustmentTypes",
                column: "ExpenseAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_AdjustmentTypes_IncomeAccountId",
                table: "AdjustmentTypes",
                column: "IncomeAccountId");

            migrationBuilder.CreateIndex(
                name: "idx_color_business_branch_name",
                table: "Colors",
                columns: new[] { "BusinessId", "BranchId", "Name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "idx_colors_branchid",
                table: "Colors",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "idx_colors_business_branch",
                table: "Colors",
                columns: new[] { "BusinessId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "idx_colors_businessid",
                table: "Colors",
                column: "BusinessId");

            migrationBuilder.CreateIndex(
                name: "idx_invoicepayments_branchid",
                table: "InvoicePayments",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "idx_invoicepayments_business_branch",
                table: "InvoicePayments",
                columns: new[] { "BusinessId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "idx_invoicepayments_businessid",
                table: "InvoicePayments",
                column: "BusinessId");

            migrationBuilder.CreateIndex(
                name: "IX_InvoicePayments_BusinessId_BranchId_CustomerId_PaymentDate",
                table: "InvoicePayments",
                columns: new[] { "BusinessId", "BranchId", "CustomerId", "PaymentDate" });

            migrationBuilder.CreateIndex(
                name: "IX_InvoicePayments_BusinessId_BranchId_PurchaseId",
                table: "InvoicePayments",
                columns: new[] { "BusinessId", "BranchId", "PurchaseId" });

            migrationBuilder.CreateIndex(
                name: "IX_InvoicePayments_BusinessId_BranchId_SaleInvoiceId",
                table: "InvoicePayments",
                columns: new[] { "BusinessId", "BranchId", "SaleInvoiceId" });

            migrationBuilder.CreateIndex(
                name: "IX_InvoicePayments_BusinessId_BranchId_SupplierId_PaymentDate",
                table: "InvoicePayments",
                columns: new[] { "BusinessId", "BranchId", "SupplierId", "PaymentDate" });

            migrationBuilder.CreateIndex(
                name: "IX_InvoicePayments_CustomerId",
                table: "InvoicePayments",
                column: "CustomerId");

            migrationBuilder.CreateIndex(
                name: "IX_InvoicePayments_PurchaseId",
                table: "InvoicePayments",
                column: "PurchaseId");

            migrationBuilder.CreateIndex(
                name: "IX_InvoicePayments_SaleInvoiceId",
                table: "InvoicePayments",
                column: "SaleInvoiceId");

            migrationBuilder.CreateIndex(
                name: "IX_InvoicePayments_SupplierId",
                table: "InvoicePayments",
                column: "SupplierId");

            migrationBuilder.CreateIndex(
                name: "idx_journalvouchers_branchid",
                table: "JournalVouchers",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "idx_journalvouchers_business_branch",
                table: "JournalVouchers",
                columns: new[] { "BusinessId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "idx_journalvouchers_businessid",
                table: "JournalVouchers",
                column: "BusinessId");

            migrationBuilder.CreateIndex(
                name: "IX_JournalVouchers_BusinessId_BranchId_VoucherDate",
                table: "JournalVouchers",
                columns: new[] { "BusinessId", "BranchId", "VoucherDate" });

            migrationBuilder.CreateIndex(
                name: "IX_JournalVouchers_BusinessId_BranchId_VoucherNo",
                table: "JournalVouchers",
                columns: new[] { "BusinessId", "BranchId", "VoucherNo" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_KitchenOrderItems_KitchenOrderId",
                table: "KitchenOrderItems",
                column: "KitchenOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_KitchenOrderItems_ProductId",
                table: "KitchenOrderItems",
                column: "ProductId");

            migrationBuilder.CreateIndex(
                name: "IX_KitchenOrders_Branch_Status",
                table: "KitchenOrders",
                columns: new[] { "BusinessId", "BranchId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_KitchenOrders_OrderId",
                table: "KitchenOrders",
                column: "OrderId");

            migrationBuilder.CreateIndex(
                name: "IX_KitchenOrders_TableOrderId",
                table: "KitchenOrders",
                column: "TableOrderId");

            migrationBuilder.CreateIndex(
                name: "idx_kitchensections_branchid",
                table: "KitchenSections",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "idx_kitchensections_business_branch",
                table: "KitchenSections",
                columns: new[] { "BusinessId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "idx_kitchensections_businessid",
                table: "KitchenSections",
                column: "BusinessId");

            migrationBuilder.CreateIndex(
                name: "IX_KitchenSections_Business_Branch_Name",
                table: "KitchenSections",
                columns: new[] { "BusinessId", "BranchId", "Name" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "idx_medicinecompanies_branchid",
                table: "MedicineCompanies",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "idx_medicinecompanies_business_branch",
                table: "MedicineCompanies",
                columns: new[] { "BusinessId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "idx_medicinecompanies_businessid",
                table: "MedicineCompanies",
                column: "BusinessId");

            migrationBuilder.CreateIndex(
                name: "idx_medicinegenerics_branchid",
                table: "MedicineGenerics",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "idx_medicinegenerics_business_branch",
                table: "MedicineGenerics",
                columns: new[] { "BusinessId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "idx_medicinegenerics_businessid",
                table: "MedicineGenerics",
                column: "BusinessId");

            migrationBuilder.CreateIndex(
                name: "IX_ModuleSettings_ModuleId_SettingKey_BranchId",
                table: "ModuleSettings",
                columns: new[] { "ModuleId", "SettingKey", "BranchId" },
                unique: true,
                filter: "[BranchId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "idx_openingstockvoucherlines_branchid",
                table: "OpeningStockVoucherLines",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "idx_openingstockvoucherlines_business_branch",
                table: "OpeningStockVoucherLines",
                columns: new[] { "BusinessId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "idx_openingstockvoucherlines_businessid",
                table: "OpeningStockVoucherLines",
                column: "BusinessId");

            migrationBuilder.CreateIndex(
                name: "IX_OpeningStockVoucherLines_ProductId",
                table: "OpeningStockVoucherLines",
                column: "ProductId");

            migrationBuilder.CreateIndex(
                name: "IX_OpeningStockVoucherLines_UnitId",
                table: "OpeningStockVoucherLines",
                column: "UnitId");

            migrationBuilder.CreateIndex(
                name: "IX_OpeningStockVoucherLines_VariantId",
                table: "OpeningStockVoucherLines",
                column: "VariantId");

            migrationBuilder.CreateIndex(
                name: "IX_OpeningStockVoucherLines_VoucherId",
                table: "OpeningStockVoucherLines",
                column: "VoucherId");

            migrationBuilder.CreateIndex(
                name: "idx_opening_stock_voucher_no",
                table: "OpeningStockVouchers",
                columns: new[] { "BusinessId", "BranchId", "VoucherNo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "idx_openingstockvouchers_branchid",
                table: "OpeningStockVouchers",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "idx_openingstockvouchers_business_branch",
                table: "OpeningStockVouchers",
                columns: new[] { "BusinessId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "idx_openingstockvouchers_businessid",
                table: "OpeningStockVouchers",
                column: "BusinessId");

            migrationBuilder.CreateIndex(
                name: "IX_OpeningStockVouchers_ReferenceVoucherId",
                table: "OpeningStockVouchers",
                column: "ReferenceVoucherId");

            migrationBuilder.CreateIndex(
                name: "IX_OpeningStockVouchers_ReversalVoucherId",
                table: "OpeningStockVouchers",
                column: "ReversalVoucherId");

            migrationBuilder.CreateIndex(
                name: "IX_OpeningStockVouchers_WarehouseId",
                table: "OpeningStockVouchers",
                column: "WarehouseId");

            migrationBuilder.CreateIndex(
                name: "idx_paymentallocations_branchid",
                table: "PaymentAllocations",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "idx_paymentallocations_business_branch",
                table: "PaymentAllocations",
                columns: new[] { "BusinessId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "idx_paymentallocations_businessid",
                table: "PaymentAllocations",
                column: "BusinessId");

            migrationBuilder.CreateIndex(
                name: "IX_PaymentAllocations_BusinessId_BranchId_InvoicePaymentId",
                table: "PaymentAllocations",
                columns: new[] { "BusinessId", "BranchId", "InvoicePaymentId" });

            migrationBuilder.CreateIndex(
                name: "IX_PaymentAllocations_BusinessId_BranchId_PurchaseId",
                table: "PaymentAllocations",
                columns: new[] { "BusinessId", "BranchId", "PurchaseId" });

            migrationBuilder.CreateIndex(
                name: "IX_PaymentAllocations_BusinessId_BranchId_SaleInvoiceId",
                table: "PaymentAllocations",
                columns: new[] { "BusinessId", "BranchId", "SaleInvoiceId" });

            migrationBuilder.CreateIndex(
                name: "IX_PaymentAllocations_InvoicePaymentId",
                table: "PaymentAllocations",
                column: "InvoicePaymentId");

            migrationBuilder.CreateIndex(
                name: "IX_PaymentAllocations_PurchaseId",
                table: "PaymentAllocations",
                column: "PurchaseId");

            migrationBuilder.CreateIndex(
                name: "IX_PaymentAllocations_SaleInvoiceId",
                table: "PaymentAllocations",
                column: "SaleInvoiceId");

            migrationBuilder.CreateIndex(
                name: "idx_posregisters_branchid",
                table: "PosRegisters",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "idx_posregisters_business_branch",
                table: "PosRegisters",
                columns: new[] { "BusinessId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "idx_posregisters_businessid",
                table: "PosRegisters",
                column: "BusinessId");

            migrationBuilder.CreateIndex(
                name: "IX_PosRegisters_BusinessId_BranchId_Name",
                table: "PosRegisters",
                columns: new[] { "BusinessId", "BranchId", "Name" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_PosRegisters_LinkedCashAccountId",
                table: "PosRegisters",
                column: "LinkedCashAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_ProductBatches_Product_Qty",
                table: "ProductBatches",
                columns: new[] { "BusinessId", "BranchId", "ProductId", "Qty" });

            migrationBuilder.CreateIndex(
                name: "IX_ProductBatches_ProductId",
                table: "ProductBatches",
                column: "ProductId");

            migrationBuilder.CreateIndex(
                name: "IX_ProductBatches_UniqueBatch",
                table: "ProductBatches",
                columns: new[] { "BusinessId", "BranchId", "WarehouseId", "ProductId", "VariantId", "BatchNo" },
                unique: true,
                filter: "[VariantId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ProductBatches_VariantId",
                table: "ProductBatches",
                column: "VariantId");

            migrationBuilder.CreateIndex(
                name: "IX_ProductBatches_WarehouseId",
                table: "ProductBatches",
                column: "WarehouseId");

            migrationBuilder.CreateIndex(
                name: "IX_ProductTypes_Code",
                table: "ProductTypes",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Recipe_Product_Active",
                table: "Recipe",
                columns: new[] { "BusinessId", "BranchId", "ProductId", "IsActive" });

            migrationBuilder.CreateIndex(
                name: "IX_Recipe_ProductId",
                table: "Recipe",
                column: "ProductId");

            migrationBuilder.CreateIndex(
                name: "IX_RecipeDetails_RawMaterialProductId",
                table: "RecipeDetails",
                column: "RawMaterialProductId");

            migrationBuilder.CreateIndex(
                name: "IX_RecipeDetails_RecipeId",
                table: "RecipeDetails",
                column: "RecipeId");

            migrationBuilder.CreateIndex(
                name: "IX_RecipeDetails_UnitId",
                table: "RecipeDetails",
                column: "UnitId");

            migrationBuilder.CreateIndex(
                name: "idx_registersessions_branchid",
                table: "RegisterSessions",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "idx_registersessions_business_branch",
                table: "RegisterSessions",
                columns: new[] { "BusinessId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "idx_registersessions_businessid",
                table: "RegisterSessions",
                column: "BusinessId");

            migrationBuilder.CreateIndex(
                name: "IX_RegisterSessions_BusinessId_BranchId_IsClosed",
                table: "RegisterSessions",
                columns: new[] { "BusinessId", "BranchId", "IsClosed" });

            migrationBuilder.CreateIndex(
                name: "IX_RegisterSessions_PosRegisterId",
                table: "RegisterSessions",
                column: "PosRegisterId",
                unique: true,
                filter: "[IsClosed] = 0 AND [IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_RegisterSessions_PosRegisterId_SessionDate",
                table: "RegisterSessions",
                columns: new[] { "PosRegisterId", "SessionDate" });

            migrationBuilder.CreateIndex(
                name: "idx_size_business_branch_name",
                table: "Sizes",
                columns: new[] { "BusinessId", "BranchId", "Name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "idx_sizes_branchid",
                table: "Sizes",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "idx_sizes_business_branch",
                table: "Sizes",
                columns: new[] { "BusinessId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "idx_sizes_businessid",
                table: "Sizes",
                column: "BusinessId");

            migrationBuilder.CreateIndex(
                name: "idx_stockadjustmentdetails_branchid",
                table: "StockAdjustmentDetails",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "idx_stockadjustmentdetails_business_branch",
                table: "StockAdjustmentDetails",
                columns: new[] { "BusinessId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "idx_stockadjustmentdetails_businessid",
                table: "StockAdjustmentDetails",
                column: "BusinessId");

            migrationBuilder.CreateIndex(
                name: "IX_StockAdjustmentDetails_ProductId",
                table: "StockAdjustmentDetails",
                column: "ProductId");

            migrationBuilder.CreateIndex(
                name: "IX_StockAdjustmentDetails_StockAdjustmentId",
                table: "StockAdjustmentDetails",
                column: "StockAdjustmentId");

            migrationBuilder.CreateIndex(
                name: "IX_StockAdjustmentDetails_UnitId",
                table: "StockAdjustmentDetails",
                column: "UnitId");

            migrationBuilder.CreateIndex(
                name: "IX_StockAdjustmentDetails_VariantId",
                table: "StockAdjustmentDetails",
                column: "VariantId");

            migrationBuilder.CreateIndex(
                name: "idx_stockadjustments_branchid",
                table: "StockAdjustments",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "idx_stockadjustments_business_branch",
                table: "StockAdjustments",
                columns: new[] { "BusinessId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "idx_stockadjustments_businessid",
                table: "StockAdjustments",
                column: "BusinessId");

            migrationBuilder.CreateIndex(
                name: "IX_StockAdjustments_AdjustmentTypeId",
                table: "StockAdjustments",
                column: "AdjustmentTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_StockAdjustments_BusinessId_BranchId_AdjustmentNo",
                table: "StockAdjustments",
                columns: new[] { "BusinessId", "BranchId", "AdjustmentNo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StockAdjustments_WarehouseId",
                table: "StockAdjustments",
                column: "WarehouseId");

            migrationBuilder.CreateIndex(
                name: "idx_stocktransfervoucherlines_branchid",
                table: "StockTransferVoucherLines",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "idx_stocktransfervoucherlines_business_branch",
                table: "StockTransferVoucherLines",
                columns: new[] { "BusinessId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "idx_stocktransfervoucherlines_businessid",
                table: "StockTransferVoucherLines",
                column: "BusinessId");

            migrationBuilder.CreateIndex(
                name: "IX_StockTransferVoucherLines_ProductId",
                table: "StockTransferVoucherLines",
                column: "ProductId");

            migrationBuilder.CreateIndex(
                name: "IX_StockTransferVoucherLines_UnitId",
                table: "StockTransferVoucherLines",
                column: "UnitId");

            migrationBuilder.CreateIndex(
                name: "IX_StockTransferVoucherLines_VariantId",
                table: "StockTransferVoucherLines",
                column: "VariantId");

            migrationBuilder.CreateIndex(
                name: "IX_StockTransferVoucherLines_VoucherId",
                table: "StockTransferVoucherLines",
                column: "VoucherId");

            migrationBuilder.CreateIndex(
                name: "idx_stock_transfer_no",
                table: "StockTransferVouchers",
                columns: new[] { "BusinessId", "BranchId", "TransferNo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "idx_stocktransfervouchers_branchid",
                table: "StockTransferVouchers",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "idx_stocktransfervouchers_business_branch",
                table: "StockTransferVouchers",
                columns: new[] { "BusinessId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "idx_stocktransfervouchers_businessid",
                table: "StockTransferVouchers",
                column: "BusinessId");

            migrationBuilder.CreateIndex(
                name: "IX_StockTransferVouchers_FromWarehouseId",
                table: "StockTransferVouchers",
                column: "FromWarehouseId");

            migrationBuilder.CreateIndex(
                name: "IX_StockTransferVouchers_ToWarehouseId",
                table: "StockTransferVouchers",
                column: "ToWarehouseId");

            migrationBuilder.CreateIndex(
                name: "IX_TableOrderItems_ProductId",
                table: "TableOrderItems",
                column: "ProductId");

            migrationBuilder.CreateIndex(
                name: "IX_TableOrderItems_TableOrderId",
                table: "TableOrderItems",
                column: "TableOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_TableOrderItems_UnitId",
                table: "TableOrderItems",
                column: "UnitId");

            migrationBuilder.CreateIndex(
                name: "IX_TableOrderItems_VariantId",
                table: "TableOrderItems",
                column: "VariantId");

            migrationBuilder.CreateIndex(
                name: "IX_TableOrders_Branch_Status",
                table: "TableOrders",
                columns: new[] { "BusinessId", "BranchId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_TableOrders_MergedIntoOrderId",
                table: "TableOrders",
                column: "MergedIntoOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_TableOrders_SaleInvoiceId",
                table: "TableOrders",
                column: "SaleInvoiceId");

            migrationBuilder.CreateIndex(
                name: "IX_TableOrders_SplitFromOrderId",
                table: "TableOrders",
                column: "SplitFromOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_TableOrders_TableId",
                table: "TableOrders",
                column: "TableId");

            migrationBuilder.AddForeignKey(
                name: "FK_Customers_Accounts_AccountId",
                table: "Customers",
                column: "AccountId",
                principalTable: "Accounts",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ExpenseCategories_Accounts_GlAccountId",
                table: "ExpenseCategories",
                column: "GlAccountId",
                principalTable: "Accounts",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_Products_KitchenSections_KitchenSectionId",
                table: "Products",
                column: "KitchenSectionId",
                principalTable: "KitchenSections",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Products_MedicineCompanies_CompanyId",
                table: "Products",
                column: "CompanyId",
                principalTable: "MedicineCompanies",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Products_MedicineGenerics_GenericId",
                table: "Products",
                column: "GenericId",
                principalTable: "MedicineGenerics",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Products_ProductTypes_ProductTypeId",
                table: "Products",
                column: "ProductTypeId",
                principalTable: "ProductTypes",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Products_ProductUnits_BaseUnitId",
                table: "Products",
                column: "BaseUnitId",
                principalTable: "ProductUnits",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_ProductUnits_Units_UnitId",
                table: "ProductUnits",
                column: "UnitId",
                principalTable: "Units",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_SaleInvoiceItems_ProductBatches_ProductBatchId",
                table: "SaleInvoiceItems",
                column: "ProductBatchId",
                principalTable: "ProductBatches",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_SaleInvoices_TableOrders_TableOrderId",
                table: "SaleInvoices",
                column: "TableOrderId",
                principalTable: "TableOrders",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_SaleInvoices_Users_WaiterId",
                table: "SaleInvoices",
                column: "WaiterId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_StockLedger_ProductUnits_UnitId",
                table: "StockLedger",
                column: "UnitId",
                principalTable: "ProductUnits",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Suppliers_Accounts_AccountId",
                table: "Suppliers",
                column: "AccountId",
                principalTable: "Accounts",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Transactions_Branches_BranchId",
                table: "Transactions",
                column: "BranchId",
                principalTable: "Branches",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Customers_Accounts_AccountId",
                table: "Customers");

            migrationBuilder.DropForeignKey(
                name: "FK_ExpenseCategories_Accounts_GlAccountId",
                table: "ExpenseCategories");

            migrationBuilder.DropForeignKey(
                name: "FK_Products_KitchenSections_KitchenSectionId",
                table: "Products");

            migrationBuilder.DropForeignKey(
                name: "FK_Products_MedicineCompanies_CompanyId",
                table: "Products");

            migrationBuilder.DropForeignKey(
                name: "FK_Products_MedicineGenerics_GenericId",
                table: "Products");

            migrationBuilder.DropForeignKey(
                name: "FK_Products_ProductTypes_ProductTypeId",
                table: "Products");

            migrationBuilder.DropForeignKey(
                name: "FK_Products_ProductUnits_BaseUnitId",
                table: "Products");

            migrationBuilder.DropForeignKey(
                name: "FK_ProductUnits_Units_UnitId",
                table: "ProductUnits");

            migrationBuilder.DropForeignKey(
                name: "FK_SaleInvoiceItems_ProductBatches_ProductBatchId",
                table: "SaleInvoiceItems");

            migrationBuilder.DropForeignKey(
                name: "FK_SaleInvoices_TableOrders_TableOrderId",
                table: "SaleInvoices");

            migrationBuilder.DropForeignKey(
                name: "FK_SaleInvoices_Users_WaiterId",
                table: "SaleInvoices");

            migrationBuilder.DropForeignKey(
                name: "FK_StockLedger_ProductUnits_UnitId",
                table: "StockLedger");

            migrationBuilder.DropForeignKey(
                name: "FK_Suppliers_Accounts_AccountId",
                table: "Suppliers");

            migrationBuilder.DropForeignKey(
                name: "FK_Transactions_Branches_BranchId",
                table: "Transactions");

            migrationBuilder.DropTable(
                name: "Colors");

            migrationBuilder.DropTable(
                name: "JournalVouchers");

            migrationBuilder.DropTable(
                name: "KitchenOrderItems");

            migrationBuilder.DropTable(
                name: "KitchenSections");

            migrationBuilder.DropTable(
                name: "MedicineCompanies");

            migrationBuilder.DropTable(
                name: "MedicineGenerics");

            migrationBuilder.DropTable(
                name: "ModuleSettings");

            migrationBuilder.DropTable(
                name: "OpeningStockVoucherLines");

            migrationBuilder.DropTable(
                name: "PaymentAllocations");

            migrationBuilder.DropTable(
                name: "ProductBatches");

            migrationBuilder.DropTable(
                name: "ProductTypes");

            migrationBuilder.DropTable(
                name: "RecipeDetails");

            migrationBuilder.DropTable(
                name: "RegisterSessions");

            migrationBuilder.DropTable(
                name: "Sizes");

            migrationBuilder.DropTable(
                name: "StockAdjustmentDetails");

            migrationBuilder.DropTable(
                name: "StockTransferVoucherLines");

            migrationBuilder.DropTable(
                name: "TableOrderItems");

            migrationBuilder.DropTable(
                name: "KitchenOrders");

            migrationBuilder.DropTable(
                name: "OpeningStockVouchers");

            migrationBuilder.DropTable(
                name: "InvoicePayments");

            migrationBuilder.DropTable(
                name: "Recipe");

            migrationBuilder.DropTable(
                name: "PosRegisters");

            migrationBuilder.DropTable(
                name: "StockAdjustments");

            migrationBuilder.DropTable(
                name: "StockTransferVouchers");

            migrationBuilder.DropTable(
                name: "TableOrders");

            migrationBuilder.DropTable(
                name: "AdjustmentTypes");

            migrationBuilder.DropIndex(
                name: "idx_transactions_branch_account_active",
                table: "Transactions");

            migrationBuilder.DropIndex(
                name: "idx_transactions_branchid",
                table: "Transactions");

            migrationBuilder.DropIndex(
                name: "idx_table_branch_number",
                table: "Tables");

            migrationBuilder.DropIndex(
                name: "idx_supplier_accountid",
                table: "Suppliers");

            migrationBuilder.DropIndex(
                name: "idx_ledger_voucher_type",
                table: "StockLedger");

            migrationBuilder.DropIndex(
                name: "IX_StockLedger_UnitId",
                table: "StockLedger");

            migrationBuilder.DropIndex(
                name: "IX_SaleInvoices_TableOrderId",
                table: "SaleInvoices");

            migrationBuilder.DropIndex(
                name: "IX_SaleInvoices_WaiterId",
                table: "SaleInvoices");

            migrationBuilder.DropIndex(
                name: "IX_SaleInvoiceItems_ProductBatchId",
                table: "SaleInvoiceItems");

            migrationBuilder.DropIndex(
                name: "idx_productunit_unit_id",
                table: "ProductUnits");

            migrationBuilder.DropIndex(
                name: "idx_product_base_unit_id",
                table: "Products");

            migrationBuilder.DropIndex(
                name: "idx_product_kitchen_section_id",
                table: "Products");

            migrationBuilder.DropIndex(
                name: "IX_Products_CompanyId",
                table: "Products");

            migrationBuilder.DropIndex(
                name: "IX_Products_GenericId",
                table: "Products");

            migrationBuilder.DropIndex(
                name: "IX_Products_ProductTypeId",
                table: "Products");

            migrationBuilder.DropIndex(
                name: "IX_ExpenseCategories_GlAccountId",
                table: "ExpenseCategories");

            migrationBuilder.DropIndex(
                name: "idx_customer_accountid",
                table: "Customers");

            migrationBuilder.DropIndex(
                name: "idx_accounts_name",
                table: "Accounts");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "Transactions");

            migrationBuilder.DropColumn(
                name: "IsActive",
                table: "Transactions");

            migrationBuilder.DropColumn(
                name: "IsReversal",
                table: "Transactions");

            migrationBuilder.DropColumn(
                name: "OriginalGroupId",
                table: "Transactions");

            migrationBuilder.DropColumn(
                name: "ReversalOfGroupId",
                table: "Transactions");

            migrationBuilder.DropColumn(
                name: "Name",
                table: "Tables");

            migrationBuilder.DropColumn(
                name: "AccountId",
                table: "Suppliers");

            migrationBuilder.DropColumn(
                name: "UnitId",
                table: "StockLedger");

            migrationBuilder.DropColumn(
                name: "UnitQuantity",
                table: "StockLedger");

            migrationBuilder.DropColumn(
                name: "UpdatedBy",
                table: "StockLedger");

            migrationBuilder.DropColumn(
                name: "IsCreditSale",
                table: "SaleInvoices");

            migrationBuilder.DropColumn(
                name: "SettlementStatus",
                table: "SaleInvoices");

            migrationBuilder.DropColumn(
                name: "TableOrderId",
                table: "SaleInvoices");

            migrationBuilder.DropColumn(
                name: "UpdatedBy",
                table: "SaleInvoices");

            migrationBuilder.DropColumn(
                name: "WaiterName",
                table: "SaleInvoices");

            migrationBuilder.DropColumn(
                name: "BatchNo",
                table: "SaleInvoiceItems");

            migrationBuilder.DropColumn(
                name: "ExpiryDate",
                table: "SaleInvoiceItems");

            migrationBuilder.DropColumn(
                name: "ProductBatchId",
                table: "SaleInvoiceItems");

            migrationBuilder.DropColumn(
                name: "CreatedBy",
                table: "Roles");

            migrationBuilder.DropColumn(
                name: "UpdatedBy",
                table: "Roles");

            migrationBuilder.DropColumn(
                name: "CreatedBy",
                table: "RolePermissions");

            migrationBuilder.DropColumn(
                name: "UpdatedBy",
                table: "RolePermissions");

            migrationBuilder.DropColumn(
                name: "CreatedBy",
                table: "RoleFormPermissions");

            migrationBuilder.DropColumn(
                name: "UpdatedBy",
                table: "RoleFormPermissions");

            migrationBuilder.DropColumn(
                name: "IsCreditPurchase",
                table: "Purchases");

            migrationBuilder.DropColumn(
                name: "PaidAmount",
                table: "Purchases");

            migrationBuilder.DropColumn(
                name: "SettlementStatus",
                table: "Purchases");

            migrationBuilder.DropColumn(
                name: "BatchNo",
                table: "PurchaseItems");

            migrationBuilder.DropColumn(
                name: "ExpiryDate",
                table: "PurchaseItems");

            migrationBuilder.DropColumn(
                name: "MRP",
                table: "PurchaseItems");

            migrationBuilder.DropColumn(
                name: "IsDefaultSaleUnit",
                table: "ProductUnits");

            migrationBuilder.DropColumn(
                name: "IsPriceOverridden",
                table: "ProductUnits");

            migrationBuilder.DropColumn(
                name: "UnitId",
                table: "ProductUnits");

            migrationBuilder.DropColumn(
                name: "BaseUnitId",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "CompanyId",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "GenericId",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "HasBatch",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "HasExpiry",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "HasRecipe",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "IsKitchenItem",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "KitchenSectionId",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "MRP",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "PreparationTime",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "ProductTypeId",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "UseAutoUnitPricing",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "CreatedBy",
                table: "Modules");

            migrationBuilder.DropColumn(
                name: "UpdatedBy",
                table: "Modules");

            migrationBuilder.DropColumn(
                name: "CreatedBy",
                table: "ModuleForms");

            migrationBuilder.DropColumn(
                name: "UpdatedBy",
                table: "ModuleForms");

            migrationBuilder.DropColumn(
                name: "GlAccountId",
                table: "ExpenseCategories");

            migrationBuilder.DropColumn(
                name: "AccountId",
                table: "Customers");

            migrationBuilder.RenameColumn(
                name: "CreatedBy",
                table: "Warehouses",
                newName: "CreatedById");

            migrationBuilder.RenameColumn(
                name: "CreatedAt",
                table: "Warehouses",
                newName: "CreatedDate");

            migrationBuilder.RenameColumn(
                name: "UpdatedBy",
                table: "Warehouses",
                newName: "ModifiedById");

            migrationBuilder.RenameColumn(
                name: "UpdatedAt",
                table: "Warehouses",
                newName: "UpdatedDate");

            migrationBuilder.RenameColumn(
                name: "CreatedBy",
                table: "Users",
                newName: "CreatedById");

            migrationBuilder.RenameColumn(
                name: "CreatedAt",
                table: "Users",
                newName: "CreatedDate");

            migrationBuilder.RenameColumn(
                name: "UpdatedBy",
                table: "Users",
                newName: "ModifiedById");

            migrationBuilder.RenameColumn(
                name: "UpdatedAt",
                table: "Users",
                newName: "UpdatedDate");

            migrationBuilder.RenameColumn(
                name: "CreatedBy",
                table: "Units",
                newName: "CreatedById");

            migrationBuilder.RenameColumn(
                name: "CreatedAt",
                table: "Units",
                newName: "CreatedDate");

            migrationBuilder.RenameColumn(
                name: "UpdatedBy",
                table: "Units",
                newName: "ModifiedById");

            migrationBuilder.RenameColumn(
                name: "UpdatedAt",
                table: "Units",
                newName: "UpdatedDate");

            migrationBuilder.RenameColumn(
                name: "DefaultConversionFactor",
                table: "Units",
                newName: "ConversionFactor");

            migrationBuilder.RenameColumn(
                name: "CreatedBy",
                table: "Tables",
                newName: "CreatedById");

            migrationBuilder.RenameColumn(
                name: "CreatedAt",
                table: "Tables",
                newName: "CreatedDate");

            migrationBuilder.RenameColumn(
                name: "UpdatedBy",
                table: "Tables",
                newName: "ModifiedById");

            migrationBuilder.RenameColumn(
                name: "UpdatedAt",
                table: "Tables",
                newName: "UpdatedDate");

            migrationBuilder.RenameColumn(
                name: "CreatedBy",
                table: "Suppliers",
                newName: "CreatedById");

            migrationBuilder.RenameColumn(
                name: "CreatedAt",
                table: "Suppliers",
                newName: "CreatedDate");

            migrationBuilder.RenameColumn(
                name: "UpdatedBy",
                table: "Suppliers",
                newName: "ModifiedById");

            migrationBuilder.RenameColumn(
                name: "UpdatedAt",
                table: "Suppliers",
                newName: "UpdatedDate");

            migrationBuilder.RenameColumn(
                name: "CreatedBy",
                table: "SubCategories",
                newName: "CreatedById");

            migrationBuilder.RenameColumn(
                name: "CreatedAt",
                table: "SubCategories",
                newName: "CreatedDate");

            migrationBuilder.RenameColumn(
                name: "UpdatedBy",
                table: "SubCategories",
                newName: "ModifiedById");

            migrationBuilder.RenameColumn(
                name: "UpdatedAt",
                table: "SubCategories",
                newName: "UpdatedDate");

            migrationBuilder.RenameColumn(
                name: "CreatedBy",
                table: "StockMovements",
                newName: "CreatedById");

            migrationBuilder.RenameColumn(
                name: "CreatedAt",
                table: "StockMovements",
                newName: "CreatedDate");

            migrationBuilder.RenameColumn(
                name: "UpdatedBy",
                table: "StockMovements",
                newName: "ModifiedById");

            migrationBuilder.RenameColumn(
                name: "UpdatedAt",
                table: "StockMovements",
                newName: "UpdatedDate");

            migrationBuilder.RenameColumn(
                name: "CreatedBy",
                table: "StockLedger",
                newName: "CreatedById");

            migrationBuilder.RenameColumn(
                name: "CreatedAt",
                table: "StockLedger",
                newName: "CreatedDate");

            migrationBuilder.RenameColumn(
                name: "VoucherId",
                table: "StockLedger",
                newName: "ModifiedById");

            migrationBuilder.RenameColumn(
                name: "UpdatedAt",
                table: "StockLedger",
                newName: "UpdatedDate");

            migrationBuilder.RenameColumn(
                name: "CreatedBy",
                table: "SaleInvoices",
                newName: "CreatedById");

            migrationBuilder.RenameColumn(
                name: "CreatedAt",
                table: "SaleInvoices",
                newName: "CreatedDate");

            migrationBuilder.RenameColumn(
                name: "WaiterId",
                table: "SaleInvoices",
                newName: "ModifiedById");

            migrationBuilder.RenameColumn(
                name: "UpdatedAt",
                table: "SaleInvoices",
                newName: "UpdatedDate");

            migrationBuilder.RenameColumn(
                name: "CreatedBy",
                table: "SaleInvoiceItems",
                newName: "CreatedById");

            migrationBuilder.RenameColumn(
                name: "CreatedAt",
                table: "SaleInvoiceItems",
                newName: "CreatedDate");

            migrationBuilder.RenameColumn(
                name: "UpdatedBy",
                table: "SaleInvoiceItems",
                newName: "ModifiedById");

            migrationBuilder.RenameColumn(
                name: "UpdatedAt",
                table: "SaleInvoiceItems",
                newName: "UpdatedDate");

            migrationBuilder.RenameColumn(
                name: "UpdatedAt",
                table: "Roles",
                newName: "UpdatedDate");

            migrationBuilder.RenameColumn(
                name: "CreatedAt",
                table: "Roles",
                newName: "CreatedDate");

            migrationBuilder.RenameColumn(
                name: "UpdatedAt",
                table: "RolePermissions",
                newName: "UpdatedDate");

            migrationBuilder.RenameColumn(
                name: "CreatedAt",
                table: "RolePermissions",
                newName: "CreatedDate");

            migrationBuilder.RenameColumn(
                name: "UpdatedAt",
                table: "RoleFormPermissions",
                newName: "UpdatedDate");

            migrationBuilder.RenameColumn(
                name: "CreatedAt",
                table: "RoleFormPermissions",
                newName: "CreatedDate");

            migrationBuilder.RenameColumn(
                name: "CreatedBy",
                table: "Recipes",
                newName: "CreatedById");

            migrationBuilder.RenameColumn(
                name: "CreatedAt",
                table: "Recipes",
                newName: "CreatedDate");

            migrationBuilder.RenameColumn(
                name: "UpdatedBy",
                table: "Recipes",
                newName: "ModifiedById");

            migrationBuilder.RenameColumn(
                name: "UpdatedAt",
                table: "Recipes",
                newName: "UpdatedDate");

            migrationBuilder.RenameColumn(
                name: "CreatedBy",
                table: "Purchases",
                newName: "CreatedById");

            migrationBuilder.RenameColumn(
                name: "CreatedAt",
                table: "Purchases",
                newName: "CreatedDate");

            migrationBuilder.RenameColumn(
                name: "UpdatedBy",
                table: "Purchases",
                newName: "ModifiedById");

            migrationBuilder.RenameColumn(
                name: "UpdatedAt",
                table: "Purchases",
                newName: "UpdatedDate");

            migrationBuilder.RenameColumn(
                name: "CreatedBy",
                table: "PurchaseItems",
                newName: "CreatedById");

            migrationBuilder.RenameColumn(
                name: "CreatedAt",
                table: "PurchaseItems",
                newName: "CreatedDate");

            migrationBuilder.RenameColumn(
                name: "UpdatedBy",
                table: "PurchaseItems",
                newName: "ModifiedById");

            migrationBuilder.RenameColumn(
                name: "UpdatedAt",
                table: "PurchaseItems",
                newName: "UpdatedDate");

            migrationBuilder.RenameColumn(
                name: "CreatedBy",
                table: "ProductVariants",
                newName: "CreatedById");

            migrationBuilder.RenameColumn(
                name: "CreatedAt",
                table: "ProductVariants",
                newName: "CreatedDate");

            migrationBuilder.RenameColumn(
                name: "UpdatedBy",
                table: "ProductVariants",
                newName: "ModifiedById");

            migrationBuilder.RenameColumn(
                name: "UpdatedAt",
                table: "ProductVariants",
                newName: "UpdatedDate");

            migrationBuilder.RenameColumn(
                name: "CreatedBy",
                table: "ProductUnits",
                newName: "CreatedById");

            migrationBuilder.RenameColumn(
                name: "CreatedAt",
                table: "ProductUnits",
                newName: "CreatedDate");

            migrationBuilder.RenameColumn(
                name: "UpdatedBy",
                table: "ProductUnits",
                newName: "ModifiedById");

            migrationBuilder.RenameColumn(
                name: "UpdatedAt",
                table: "ProductUnits",
                newName: "UpdatedDate");

            migrationBuilder.RenameColumn(
                name: "CreatedBy",
                table: "Products",
                newName: "CreatedById");

            migrationBuilder.RenameColumn(
                name: "CreatedAt",
                table: "Products",
                newName: "CreatedDate");

            migrationBuilder.RenameColumn(
                name: "UpdatedBy",
                table: "Products",
                newName: "ModifiedById");

            migrationBuilder.RenameColumn(
                name: "UpdatedAt",
                table: "Products",
                newName: "UpdatedDate");

            migrationBuilder.RenameColumn(
                name: "CreatedBy",
                table: "ProductImages",
                newName: "CreatedById");

            migrationBuilder.RenameColumn(
                name: "CreatedAt",
                table: "ProductImages",
                newName: "CreatedDate");

            migrationBuilder.RenameColumn(
                name: "UpdatedBy",
                table: "ProductImages",
                newName: "ModifiedById");

            migrationBuilder.RenameColumn(
                name: "UpdatedAt",
                table: "ProductImages",
                newName: "UpdatedDate");

            migrationBuilder.RenameColumn(
                name: "CreatedBy",
                table: "ProductBarcodes",
                newName: "CreatedById");

            migrationBuilder.RenameColumn(
                name: "CreatedAt",
                table: "ProductBarcodes",
                newName: "CreatedDate");

            migrationBuilder.RenameColumn(
                name: "UpdatedBy",
                table: "ProductBarcodes",
                newName: "ModifiedById");

            migrationBuilder.RenameColumn(
                name: "UpdatedAt",
                table: "ProductBarcodes",
                newName: "UpdatedDate");

            migrationBuilder.RenameColumn(
                name: "CreatedBy",
                table: "Payments",
                newName: "CreatedById");

            migrationBuilder.RenameColumn(
                name: "CreatedAt",
                table: "Payments",
                newName: "CreatedDate");

            migrationBuilder.RenameColumn(
                name: "UpdatedBy",
                table: "Payments",
                newName: "ModifiedById");

            migrationBuilder.RenameColumn(
                name: "UpdatedAt",
                table: "Payments",
                newName: "UpdatedDate");

            migrationBuilder.RenameColumn(
                name: "CreatedBy",
                table: "Orders",
                newName: "CreatedById");

            migrationBuilder.RenameColumn(
                name: "CreatedAt",
                table: "Orders",
                newName: "CreatedDate");

            migrationBuilder.RenameColumn(
                name: "UpdatedBy",
                table: "Orders",
                newName: "ModifiedById");

            migrationBuilder.RenameColumn(
                name: "UpdatedAt",
                table: "Orders",
                newName: "UpdatedDate");

            migrationBuilder.RenameColumn(
                name: "CreatedBy",
                table: "OrderItems",
                newName: "CreatedById");

            migrationBuilder.RenameColumn(
                name: "CreatedAt",
                table: "OrderItems",
                newName: "CreatedDate");

            migrationBuilder.RenameColumn(
                name: "UpdatedBy",
                table: "OrderItems",
                newName: "ModifiedById");

            migrationBuilder.RenameColumn(
                name: "UpdatedAt",
                table: "OrderItems",
                newName: "UpdatedDate");

            migrationBuilder.RenameColumn(
                name: "UpdatedAt",
                table: "Modules",
                newName: "UpdatedDate");

            migrationBuilder.RenameColumn(
                name: "CreatedAt",
                table: "Modules",
                newName: "CreatedDate");

            migrationBuilder.RenameColumn(
                name: "UpdatedAt",
                table: "ModuleForms",
                newName: "UpdatedDate");

            migrationBuilder.RenameColumn(
                name: "CreatedAt",
                table: "ModuleForms",
                newName: "CreatedDate");

            migrationBuilder.RenameColumn(
                name: "CreatedBy",
                table: "MenuItemVariants",
                newName: "CreatedById");

            migrationBuilder.RenameColumn(
                name: "CreatedAt",
                table: "MenuItemVariants",
                newName: "CreatedDate");

            migrationBuilder.RenameColumn(
                name: "UpdatedBy",
                table: "MenuItemVariants",
                newName: "ModifiedById");

            migrationBuilder.RenameColumn(
                name: "UpdatedAt",
                table: "MenuItemVariants",
                newName: "UpdatedDate");

            migrationBuilder.RenameColumn(
                name: "CreatedBy",
                table: "MenuItems",
                newName: "CreatedById");

            migrationBuilder.RenameColumn(
                name: "CreatedAt",
                table: "MenuItems",
                newName: "CreatedDate");

            migrationBuilder.RenameColumn(
                name: "UpdatedBy",
                table: "MenuItems",
                newName: "ModifiedById");

            migrationBuilder.RenameColumn(
                name: "UpdatedAt",
                table: "MenuItems",
                newName: "UpdatedDate");

            migrationBuilder.RenameColumn(
                name: "CreatedBy",
                table: "MenuItemAddons",
                newName: "CreatedById");

            migrationBuilder.RenameColumn(
                name: "CreatedAt",
                table: "MenuItemAddons",
                newName: "CreatedDate");

            migrationBuilder.RenameColumn(
                name: "UpdatedBy",
                table: "MenuItemAddons",
                newName: "ModifiedById");

            migrationBuilder.RenameColumn(
                name: "UpdatedAt",
                table: "MenuItemAddons",
                newName: "UpdatedDate");

            migrationBuilder.RenameColumn(
                name: "CreatedBy",
                table: "MenuCategories",
                newName: "CreatedById");

            migrationBuilder.RenameColumn(
                name: "CreatedAt",
                table: "MenuCategories",
                newName: "CreatedDate");

            migrationBuilder.RenameColumn(
                name: "UpdatedBy",
                table: "MenuCategories",
                newName: "ModifiedById");

            migrationBuilder.RenameColumn(
                name: "UpdatedAt",
                table: "MenuCategories",
                newName: "UpdatedDate");

            migrationBuilder.RenameColumn(
                name: "CreatedBy",
                table: "LowStockAlerts",
                newName: "CreatedById");

            migrationBuilder.RenameColumn(
                name: "CreatedAt",
                table: "LowStockAlerts",
                newName: "CreatedDate");

            migrationBuilder.RenameColumn(
                name: "UpdatedBy",
                table: "LowStockAlerts",
                newName: "ModifiedById");

            migrationBuilder.RenameColumn(
                name: "UpdatedAt",
                table: "LowStockAlerts",
                newName: "UpdatedDate");

            migrationBuilder.RenameColumn(
                name: "CreatedBy",
                table: "InventoryItems",
                newName: "CreatedById");

            migrationBuilder.RenameColumn(
                name: "CreatedAt",
                table: "InventoryItems",
                newName: "CreatedDate");

            migrationBuilder.RenameColumn(
                name: "UpdatedBy",
                table: "InventoryItems",
                newName: "ModifiedById");

            migrationBuilder.RenameColumn(
                name: "UpdatedAt",
                table: "InventoryItems",
                newName: "UpdatedDate");

            migrationBuilder.RenameColumn(
                name: "CreatedBy",
                table: "Expenses",
                newName: "CreatedById");

            migrationBuilder.RenameColumn(
                name: "CreatedAt",
                table: "Expenses",
                newName: "CreatedDate");

            migrationBuilder.RenameColumn(
                name: "UpdatedBy",
                table: "Expenses",
                newName: "ModifiedById");

            migrationBuilder.RenameColumn(
                name: "UpdatedAt",
                table: "Expenses",
                newName: "UpdatedDate");

            migrationBuilder.RenameColumn(
                name: "CreatedBy",
                table: "ExpenseCategories",
                newName: "CreatedById");

            migrationBuilder.RenameColumn(
                name: "CreatedAt",
                table: "ExpenseCategories",
                newName: "CreatedDate");

            migrationBuilder.RenameColumn(
                name: "UpdatedBy",
                table: "ExpenseCategories",
                newName: "ModifiedById");

            migrationBuilder.RenameColumn(
                name: "UpdatedAt",
                table: "ExpenseCategories",
                newName: "UpdatedDate");

            migrationBuilder.RenameColumn(
                name: "CreatedBy",
                table: "Customers",
                newName: "CreatedById");

            migrationBuilder.RenameColumn(
                name: "CreatedAt",
                table: "Customers",
                newName: "CreatedDate");

            migrationBuilder.RenameColumn(
                name: "UpdatedBy",
                table: "Customers",
                newName: "ModifiedById");

            migrationBuilder.RenameColumn(
                name: "UpdatedAt",
                table: "Customers",
                newName: "UpdatedDate");

            migrationBuilder.RenameColumn(
                name: "CreatedBy",
                table: "CashRegisters",
                newName: "CreatedById");

            migrationBuilder.RenameColumn(
                name: "CreatedAt",
                table: "CashRegisters",
                newName: "CreatedDate");

            migrationBuilder.RenameColumn(
                name: "UpdatedBy",
                table: "CashRegisters",
                newName: "ModifiedById");

            migrationBuilder.RenameColumn(
                name: "UpdatedAt",
                table: "CashRegisters",
                newName: "UpdatedDate");

            migrationBuilder.RenameColumn(
                name: "CreatedBy",
                table: "Businesses",
                newName: "CreatedById");

            migrationBuilder.RenameColumn(
                name: "CreatedAt",
                table: "Businesses",
                newName: "CreatedDate");

            migrationBuilder.RenameColumn(
                name: "UpdatedBy",
                table: "Businesses",
                newName: "ModifiedById");

            migrationBuilder.RenameColumn(
                name: "UpdatedAt",
                table: "Businesses",
                newName: "UpdatedDate");

            migrationBuilder.RenameColumn(
                name: "CreatedBy",
                table: "Brands",
                newName: "CreatedById");

            migrationBuilder.RenameColumn(
                name: "CreatedAt",
                table: "Brands",
                newName: "CreatedDate");

            migrationBuilder.RenameColumn(
                name: "UpdatedBy",
                table: "Brands",
                newName: "ModifiedById");

            migrationBuilder.RenameColumn(
                name: "UpdatedAt",
                table: "Brands",
                newName: "UpdatedDate");

            migrationBuilder.RenameColumn(
                name: "CreatedBy",
                table: "Branches",
                newName: "CreatedById");

            migrationBuilder.RenameColumn(
                name: "CreatedAt",
                table: "Branches",
                newName: "CreatedDate");

            migrationBuilder.RenameColumn(
                name: "UpdatedBy",
                table: "Branches",
                newName: "ModifiedById");

            migrationBuilder.RenameColumn(
                name: "UpdatedAt",
                table: "Branches",
                newName: "UpdatedDate");

            migrationBuilder.RenameColumn(
                name: "CreatedBy",
                table: "Accounts",
                newName: "CreatedById");

            migrationBuilder.RenameColumn(
                name: "CreatedAt",
                table: "Accounts",
                newName: "CreatedDate");

            migrationBuilder.RenameColumn(
                name: "UpdatedBy",
                table: "Accounts",
                newName: "ModifiedById");

            migrationBuilder.RenameColumn(
                name: "UpdatedAt",
                table: "Accounts",
                newName: "UpdatedDate");

            migrationBuilder.AlterColumn<int>(
                name: "CreatedById",
                table: "Warehouses",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AlterColumn<int>(
                name: "CreatedById",
                table: "Users",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AlterColumn<string>(
                name: "Description",
                table: "Units",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(500)",
                oldMaxLength: 500,
                oldDefaultValue: "");

            migrationBuilder.AlterColumn<int>(
                name: "CreatedById",
                table: "Units",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AlterColumn<int>(
                name: "CreatedById",
                table: "Tables",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AlterColumn<int>(
                name: "CreatedById",
                table: "Suppliers",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AlterColumn<int>(
                name: "CreatedById",
                table: "SubCategories",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AlterColumn<int>(
                name: "CreatedById",
                table: "StockMovements",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AlterColumn<int>(
                name: "CreatedById",
                table: "StockLedger",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AlterColumn<int>(
                name: "CreatedById",
                table: "SaleInvoices",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AlterColumn<int>(
                name: "CreatedById",
                table: "SaleInvoiceItems",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AlterColumn<int>(
                name: "CreatedById",
                table: "Recipes",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AlterColumn<int>(
                name: "CreatedById",
                table: "Purchases",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AlterColumn<int>(
                name: "CreatedById",
                table: "PurchaseItems",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AlterColumn<int>(
                name: "CreatedById",
                table: "ProductVariants",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AlterColumn<int>(
                name: "CreatedById",
                table: "ProductUnits",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AlterColumn<int>(
                name: "CreatedById",
                table: "Products",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AlterColumn<int>(
                name: "CreatedById",
                table: "ProductImages",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AlterColumn<int>(
                name: "CreatedById",
                table: "ProductBarcodes",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AlterColumn<int>(
                name: "CreatedById",
                table: "Payments",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AlterColumn<int>(
                name: "CreatedById",
                table: "Orders",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AlterColumn<int>(
                name: "CreatedById",
                table: "OrderItems",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AlterColumn<int>(
                name: "CreatedById",
                table: "MenuItemVariants",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AlterColumn<int>(
                name: "CreatedById",
                table: "MenuItems",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AlterColumn<int>(
                name: "CreatedById",
                table: "MenuItemAddons",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AlterColumn<int>(
                name: "CreatedById",
                table: "MenuCategories",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AlterColumn<int>(
                name: "CreatedById",
                table: "LowStockAlerts",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AlterColumn<int>(
                name: "CreatedById",
                table: "InventoryItems",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AlterColumn<int>(
                name: "CreatedById",
                table: "Expenses",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AlterColumn<int>(
                name: "CreatedById",
                table: "ExpenseCategories",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AlterColumn<int>(
                name: "CreatedById",
                table: "Customers",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AlterColumn<int>(
                name: "CreatedById",
                table: "CashRegisters",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AlterColumn<int>(
                name: "CreatedById",
                table: "Businesses",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AlterColumn<int>(
                name: "CreatedById",
                table: "Brands",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AlterColumn<int>(
                name: "CreatedById",
                table: "Branches",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AlterColumn<bool>(
                name: "IsDeleted",
                table: "Accounts",
                type: "bit",
                nullable: false,
                oldClrType: typeof(bool),
                oldType: "bit",
                oldDefaultValue: false);

            migrationBuilder.AlterColumn<int>(
                name: "CreatedById",
                table: "Accounts",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int",
                oldDefaultValue: 1);

            migrationBuilder.AddColumn<int>(
                name: "BranchId",
                table: "Accounts",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "BusinessId",
                table: "Accounts",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.CreateTable(
                name: "CashFlowTransactions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BranchId = table.Column<int>(type: "int", nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    BusinessId = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                    CreatedDate = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETUTCDATE()"),
                    CreatedById = table.Column<int>(type: "int", nullable: true),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    UpdatedDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModifiedById = table.Column<int>(type: "int", nullable: true),
                    PaymentMethod = table.Column<int>(type: "int", nullable: false),
                    ReferenceId = table.Column<int>(type: "int", nullable: true),
                    ReferenceNo = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    TransactionDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    TransactionType = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CashFlowTransactions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CashFlowTransactions_Branches_BranchId",
                        column: x => x.BranchId,
                        principalTable: "Branches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.UpdateData(
                table: "Branches",
                keyColumn: "Id",
                keyValue: 1,
                column: "CreatedDate",
                value: new DateTime(2026, 6, 17, 11, 51, 17, 596, DateTimeKind.Utc).AddTicks(4870));

            migrationBuilder.UpdateData(
                table: "Businesses",
                keyColumn: "Id",
                keyValue: 1,
                column: "CreatedDate",
                value: new DateTime(2026, 6, 17, 11, 51, 17, 596, DateTimeKind.Utc).AddTicks(3985));

            migrationBuilder.CreateIndex(
                name: "idx_table_branch_number",
                table: "Tables",
                columns: new[] { "BranchId", "TableNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "idx_accounts_branchid",
                table: "Accounts",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "idx_accounts_business_branch",
                table: "Accounts",
                columns: new[] { "BusinessId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "idx_accounts_business_branch_name",
                table: "Accounts",
                columns: new[] { "BusinessId", "BranchId", "Name" });

            migrationBuilder.CreateIndex(
                name: "idx_accounts_businessid",
                table: "Accounts",
                column: "BusinessId");

            migrationBuilder.CreateIndex(
                name: "idx_cashflowtransactions_branchid",
                table: "CashFlowTransactions",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "idx_cashflowtransactions_business_branch",
                table: "CashFlowTransactions",
                columns: new[] { "BusinessId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "idx_cashflowtransactions_businessid",
                table: "CashFlowTransactions",
                column: "BusinessId");

            migrationBuilder.CreateIndex(
                name: "IX_CashFlowTransactions_BusinessId_BranchId_TransactionDate",
                table: "CashFlowTransactions",
                columns: new[] { "BusinessId", "BranchId", "TransactionDate" });

            migrationBuilder.CreateIndex(
                name: "IX_CashFlowTransactions_BusinessId_BranchId_TransactionType",
                table: "CashFlowTransactions",
                columns: new[] { "BusinessId", "BranchId", "TransactionType" });

            migrationBuilder.AddForeignKey(
                name: "FK_Accounts_Branches_BranchId",
                table: "Accounts",
                column: "BranchId",
                principalTable: "Branches",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
