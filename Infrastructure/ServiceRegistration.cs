using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using POSSystem.Application;
using POSSystem.Application.Ai.Interfaces;
using POSSystem.Application.Ai.Options;
using POSSystem.Application.Dashboard;
using POSSystem.Infrastructure.Services.Ai;
using POSSystem.Application.Orders.Interfaces;
using POSSystem.Application.Menu.Interfaces;
using POSSystem.Application.Inventory.Interfaces;
using POSSystem.Application.Recipe.Interfaces;
using POSSystem.Application.Brand.Interfaces;
using POSSystem.Application.Product.Interfaces;
using POSSystem.Application.Unit.Interfaces;
using POSSystem.Application.Business.Interfaces;
using POSSystem.Application.Branch.Interfaces;
using POSSystem.Application.Users.Interfaces;
using POSSystem.Application.Navigation.Interfaces;
using POSSystem.Application.Modules.Interfaces;
using POSSystem.Application.Warehouse.Interfaces;
using POSSystem.Application.Supplier.Interfaces;
using POSSystem.Application.Purchase.Interfaces;
using POSSystem.Application.OpeningStock.Interfaces;
using POSSystem.Application.StockTransfer.Interfaces;
using POSSystem.Application.StockAdjustment.Interfaces;
using POSSystem.Application.Stock.Interfaces;
using POSSystem.Application.Sales.Interfaces;
using POSSystem.Application.Customer.Interfaces;
using POSSystem.Application.Accounting.Interfaces;
using POSSystem.Application.CashFlow.Interfaces;
using POSSystem.Application.Ledger.Interfaces;
using POSSystem.Application.Barcode.Interfaces;
using POSSystem.Application.CodeSequence.Interfaces;
using POSSystem.Application.ModuleSettings.Interfaces;
using POSSystem.Application.Kitchen.Interfaces;
using POSSystem.Application.Medical.Interfaces;
using POSSystem.Application.ProductRecipes.Interfaces;
using POSSystem.Application.Tables.Interfaces;
using POSSystem.Application.Common.Interfaces;
using POSSystem.Application.License.Interfaces;
using POSSystem.Application.License.Options;
using POSSystem.Application.Payments.Interfaces;
using POSSystem.Application.Expense.Interfaces;
using POSSystem.Application.Reports.Interfaces;
using POSSystem.Application.OpeningStock.Options;
using POSSystem.Application.StockAdjustment.Options;
using POSSystem.Infrastructure.License;
using POSSystem.Infrastructure.Repositories;
using POSSystem.Infrastructure.Security;
using POSSystem.Infrastructure.Services;

namespace POSSystem.Infrastructure;

public static class ServiceRegistration
{
    public static IServiceCollection AddInfrastructureServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<LicenseOptions>(configuration.GetSection(LicenseOptions.SectionName));
        services.Configure<StockAdjustmentOptions>(configuration.GetSection(StockAdjustmentOptions.SectionName));
        services.Configure<OpeningStockOptions>(configuration.GetSection(OpeningStockOptions.SectionName));
        services.Configure<AiOptions>(configuration.GetSection(AiOptions.SectionName));
        services.AddSingleton<ILicenseService, LicenseService>();
        services.AddScoped<ILicenseUsageProvider, LicenseUsageProvider>();

        // Register repositories
        services.AddScoped<IOrderRepository, OrderRepository>();
        services.AddScoped<IMenuRepository, MenuRepository>();
        services.AddScoped<IInventoryRepository, InventoryRepository>();
        services.AddScoped<IRecipeRepository, RecipeRepository>();
        services.AddScoped<IBrandRepository, BrandRepository>();
        services.AddScoped<IProductRepository, ProductRepository>();
        services.AddScoped<IBarcodePrintRepository, BarcodePrintRepository>();
        services.AddScoped<IUnitRepository, UnitRepository>();
        services.AddScoped<IBusinessRepository, BusinessRepository>();
        services.AddScoped<IBranchRepository, BranchRepository>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IRoleRepository, RoleRepository>();
        services.AddScoped<IModuleRepository, ModuleRepository>();
        services.AddScoped<INavigationMenuRepository, NavigationMenuRepository>();
        services.AddScoped<IPasswordHasher, BcryptPasswordHasher>();

        // Register warehouse, supplier, purchase, stock repositories
        services.AddScoped<IWarehouseRepository, WarehouseRepository>();
        services.AddScoped<ISupplierRepository, SupplierRepository>();
        services.AddScoped<IPurchaseRepository, PurchaseRepository>();
        services.AddScoped<IOpeningStockRepository, OpeningStockRepository>();
        services.AddScoped<IStockTransferRepository, StockTransferRepository>();
        services.AddScoped<IStockAdjustmentRepository, StockAdjustmentRepository>();
        services.AddScoped<IStockLedgerRepository, StockLedgerRepository>();
        services.AddScoped<ILowStockAlertRepository, LowStockAlertRepository>();

        // Register sales repository
        services.AddScoped<ISalesRepository, SalesRepository>();

        // Register customer repository
        services.AddScoped<ICustomerRepository, CustomerRepository>();

        // Register cash flow repository
        services.AddScoped<ICashFlowRepository, CashFlowRepository>();
        services.AddScoped<IPosRegisterRepository, PosRegisterRepository>();

        // General ledger
        services.AddScoped<IGlAccountRepository, GlAccountRepository>();
        services.AddScoped<IAccountingRepository, AccountingRepository>();
        services.AddScoped<IAccountLedgerRepository, AccountLedgerRepository>();
        services.AddScoped<ITrialBalanceRepository, TrialBalanceRepository>();
        services.AddScoped<IGlReportingRepository, GlReportingRepository>();
        services.AddScoped<GlBackfillService>();
        services.AddScoped<OpeningStockDuplicateCleanupService>();

        // Party ledger (customer receivable / supplier payable)
        services.AddScoped<IPartyLedgerRepository, PartyLedgerRepository>();

        // Invoice payments (sales / purchase)
        services.AddScoped<IInvoicePaymentRepository, InvoicePaymentRepository>();

        // Expenses
        services.AddScoped<IExpenseRepository, ExpenseRepository>();

        // AI Assistant
        services.AddScoped<IAiSettingsRepository, AiSettingsRepository>();
        services.AddScoped<IAiUsageRepository, AiUsageRepository>();
        services.AddScoped<IAiChatProvider, OpenAiChatProvider>();
        services.AddScoped<IStockLevelReader, StockLevelReader>();
        services.AddScoped<IAiFunction, SalesFunction>();
        services.AddScoped<IAiFunction, SalesBreakdownFunction>();
        services.AddScoped<IAiFunction, ProductSalesFunction>();
        services.AddScoped<IAiFunction, ProfitLossFunction>();
        services.AddScoped<IAiFunction, ProfitTrendFunction>();
        services.AddScoped<IAiFunction, ExpensesFunction>();
        services.AddScoped<IAiFunction, LowStockFunction>();
        services.AddScoped<IAiFunction, InventoryFunction>();
        services.AddScoped<IAiFunction, CashAndBankFunction>();
        services.AddScoped<IAiFunction, CashFlowFunction>();
        services.AddScoped<IAiFunction, CustomerInsightsFunction>();
        services.AddScoped<IAiFunction, AccountBalancesFunction>();
        services.AddScoped<IAiFunction, AccountLedgerFunction>();
        services.AddScoped<IAiFunction, PartyLedgerFunction>();
        services.AddScoped<IAiFunction, BusinessHealthFunction>();
        services.AddScoped<IAiFunction, SalesForecastFunction>();
        services.AddScoped<IAiFunction, WarningsFunction>();
        services.AddScoped<IAiFunction, ProductInfoFunction>();
        services.AddScoped<IAiFunction, RestaurantSalesFunction>();
        services.AddScoped<IAiFunction, RestaurantNowFunction>();
        services.AddScoped<IAiFunction, MedicineStockFunction>();
        services.AddScoped<IAiFunction, StockAdjustmentsFunction>();
        services.AddScoped<IAiFunction, PurchasesFunction>();
        services.AddScoped<IAiFunction, CustomerBalanceFunction>();
        services.AddScoped<IAiFunction, CustomerCountFunction>();
        services.AddScoped<IAiFunction, CustomerCreditFunction>();
        services.AddScoped<IAiFunction, SupplierPayableFunction>();
        services.AddScoped<IAiFunction, CreditAgingFunction>();

        // Reports
        services.AddScoped<IReportRepository, ReportRepository>();
        services.AddScoped<POSSystem.Application.Returns.IReturnRepository, ReturnRepository>();

        // Centralized code generation
        services.AddScoped<ICodeGeneratorService, CodeGeneratorService>();
        services.AddScoped<ICodeSequenceService, CodeSequenceService>();
        services.AddScoped<IModuleSettingService, ModuleSettingService>();
        services.AddScoped<IKitchenOrderService, KitchenOrderService>();
        services.AddScoped<IMedicalBatchService, MedicalBatchService>();
        services.AddScoped<IMedicineMasterService, MedicineMasterService>();
        services.AddScoped<ITableManagementService, TableManagementService>();
        services.AddScoped<IProductRecipeService, ProductRecipeService>();
        services.AddScoped<POSSystem.Application.ProductPackages.Interfaces.IProductPackageService, ProductPackageService>();
        services.AddScoped<POSSystem.Application.Packing.Interfaces.IPackingService, PackingService>();
        services.AddScoped<IProductRecipeRuntimeService, ProductRecipeRuntimeService>();

        services.AddScoped<IExceptionLogService, ExceptionLogService>();

        // Add other infrastructure services here

        return services;
    }
}