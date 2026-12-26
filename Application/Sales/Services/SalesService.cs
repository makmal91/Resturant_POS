using POSSystem.Application.Accounting.Interfaces;
using POSSystem.Application.Auth.Interfaces;
using POSSystem.Application.Common.Constants;
using POSSystem.Application.Common.DTOs;
using POSSystem.Application.Common.Helpers;
using POSSystem.Application.Common.Interfaces;
using POSSystem.Application.Kitchen.Interfaces;
using POSSystem.Application.Medical.DTOs;
using POSSystem.Application.Medical.Interfaces;
using POSSystem.Application.ModuleSettings.Interfaces;
using POSSystem.Application.Payments.Interfaces;
using POSSystem.Application.Product.Interfaces;
using POSSystem.Application.ProductRecipes.DTOs;
using POSSystem.Application.ProductRecipes.Interfaces;
using POSSystem.Application.Sales.DTOs;
using POSSystem.Application.Sales.Interfaces;
using POSSystem.Application.Stock.Interfaces;
using POSSystem.Application.Tables.Interfaces;
using POSSystem.Domain;
using POSSystem.Application.Customer.Interfaces;
using ProductEntity = POSSystem.Domain.Product;

namespace POSSystem.Application.Sales.Services;

public class SalesService : ISalesService
{
    private readonly ISalesRepository _salesRepository;
    private readonly IStockLedgerRepository _stockLedgerRepository;
    private readonly IProductRepository _productRepository;
    private readonly ILowStockAlertService _lowStockAlertService;
    private readonly IInvoicePaymentService _invoicePaymentService;
    private readonly ICodeGeneratorService _codeGenerator;
    private readonly IStockValidationService _stockValidationService;
    private readonly IUnitPricingService _unitPricingService;
    private readonly IFeaturePermissionService _featurePermission;
    private readonly IAccountingIntegrationService _accountingIntegration;
    private readonly IAccountingRepository _accountingRepository;
    private readonly IMedicalBatchService _medicalBatchService;
    private readonly IKitchenOrderService _kitchenOrderService;
    private readonly ITableManagementService _tableManagementService;
    private readonly IProductRecipeRuntimeService _recipeRuntime;
    private readonly IModuleSettingService _moduleSettings;
    private readonly ICustomerRepository _customerRepository;
    private readonly POSSystem.Application.Returns.IReturnRepository _returnRepository;

    public SalesService(
        ISalesRepository salesRepository,
        IStockLedgerRepository stockLedgerRepository,
        IProductRepository productRepository,
        ILowStockAlertService lowStockAlertService,
        IInvoicePaymentService invoicePaymentService,
        ICodeGeneratorService codeGenerator,
        IStockValidationService stockValidationService,
        IUnitPricingService unitPricingService,
        IFeaturePermissionService featurePermission,
        IAccountingIntegrationService accountingIntegration,
        IAccountingRepository accountingRepository,
        IMedicalBatchService medicalBatchService,
        IKitchenOrderService kitchenOrderService,
        ITableManagementService tableManagementService,
        IProductRecipeRuntimeService recipeRuntime,
        IModuleSettingService moduleSettings,
        ICustomerRepository customerRepository,
        POSSystem.Application.Returns.IReturnRepository returnRepository)
    {
        _salesRepository = salesRepository;
        _stockLedgerRepository = stockLedgerRepository;
        _productRepository = productRepository;
        _lowStockAlertService = lowStockAlertService;
        _invoicePaymentService = invoicePaymentService;
        _codeGenerator = codeGenerator;
        _stockValidationService = stockValidationService;
        _unitPricingService = unitPricingService;
        _featurePermission = featurePermission;
        _accountingIntegration = accountingIntegration;
        _accountingRepository = accountingRepository;
        _medicalBatchService = medicalBatchService;
        _kitchenOrderService = kitchenOrderService;
        _tableManagementService = tableManagementService;
        _recipeRuntime = recipeRuntime;
        _moduleSettings = moduleSettings;
        _customerRepository = customerRepository;
        _returnRepository = returnRepository;
    }

    private async Task<(bool Enabled, bool Inclusive)> GetTaxConfigAsync(int branchId)
    {
        var enabled = await _moduleSettings.GetBool(
            ModuleSettingKeys.Product, ModuleSettingKeys.ProductSettings.EnableTax, branchId);
        if (!enabled)
            return (false, false);
        var inclusive = await _moduleSettings.GetBool(
            ModuleSettingKeys.Product, ModuleSettingKeys.ProductSettings.TaxInclusive, branchId);
        return (true, inclusive);
    }

    private static decimal ActiveTaxPercent(ProductEntity product) =>
        product.TaxRate is { IsDeleted: false, IsActive: true } t ? t.Rate : 0m;

    public async Task<PosProductLookupDto?> GetProductByBarcodeAsync(
        string barcode, int businessId, int branchId, int? warehouseId = null)
    {
        var product = await _salesRepository.GetProductByBarcodeAsync(barcode, businessId, branchId);
        if (product == null) return null;

        var matchedBarcode = product.Barcodes.FirstOrDefault(b => b.BarcodeValue == barcode);
        decimal stock = 0;
        if (warehouseId.HasValue && warehouseId.Value > 0)
        {
            var variantId = matchedBarcode?.ProductVariantId;
            stock = await _stockLedgerRepository.GetCurrentStockAsync(
                businessId, branchId, product.Id, variantId, warehouseId.Value);
        }

        var packageStock = await GetPackageAvailableAsync(product, businessId, branchId, warehouseId);
        if (packageStock.HasValue)
        {
            // Packages switched off for this customer: they cannot be sold at POS.
            if (!await _featurePermission.IsPackagesEnabledAsync())
                return null;
            stock = packageStock.Value;
        }

        var taxCfg = await GetTaxConfigAsync(branchId);
        return MapProductToLookup(product, matchedBarcode, barcode, stock, taxCfg.Enabled);
    }

    /// <summary>
    /// A package keeps no stock of its own, so POS shows how many packages can still be made from the
    /// components' stock (the scarcest component decides). Null when the product is not a package.
    /// </summary>
    private async Task<decimal?> GetPackageAvailableAsync(
        ProductEntity product, int businessId, int branchId, int? warehouseId)
    {
        if (product.TrackStock != false)
            return null;

        RecipeSaleResolution resolution;
        try
        {
            resolution = await _recipeRuntime.ResolveForSaleAsync(product.Id, 1m, businessId, branchId);
        }
        catch (InvalidOperationException)
        {
            return null;
        }

        if (!resolution.IsPackage)
            return null;

        // The same raw material can appear in several components: add them up before comparing.
        var needPerPackage = resolution.IngredientLines
            .GroupBy(l => l.ProductId)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.BaseQuantity));
        if (needPerPackage.Count == 0)
            return null;

        var stockMap = await _stockLedgerRepository.GetStockForProductsAsync(
            businessId, branchId, needPerPackage.Keys, warehouseId);

        decimal? available = null;
        foreach (var (componentId, need) in needPerPackage)
        {
            if (need <= 0) continue;
            var onHand = stockMap.TryGetValue($"{componentId}:0", out var s) ? s : 0m;
            var canMake = Math.Floor(Math.Max(0m, onHand) / need);
            available = available.HasValue ? Math.Min(available.Value, canMake) : canMake;
        }

        return available ?? 0m;
    }

    public async Task<List<PosProductLookupDto>> SearchProductsAsync(string query, int businessId, int branchId)
    {
        if (string.IsNullOrWhiteSpace(query)) return new List<PosProductLookupDto>();

        var products = await _salesRepository.SearchProductsAsync(query.Trim(), businessId, branchId, 20);
        var packagesEnabled = await _featurePermission.IsPackagesEnabledAsync();
        var lookups = new List<PosProductLookupDto>();
        var taxCfgS = await GetTaxConfigAsync(branchId);
        foreach (var p in products)
        {
            if (!packagesEnabled &&
                await GetPackageAvailableAsync(p, businessId, branchId, null) != null)
                continue; // packages are switched off: not sellable at POS
            lookups.Add(MapProductToLookup(p, null, string.Empty, 0, taxCfgS.Enabled));
        }
        return lookups;
    }

    public async Task<List<PosSearchGroupDto>> SearchProductsGroupedAsync(
        string query, int businessId, int branchId, int? warehouseId)
    {
        if (string.IsNullOrWhiteSpace(query)) return new List<PosSearchGroupDto>();

        var products = await _salesRepository.SearchProductsAsync(query.Trim(), businessId, branchId, 20);
        if (products.Count == 0) return new List<PosSearchGroupDto>();

        // Fetch stock for all found products in one query
        var productIds = products.Select(p => p.Id).Distinct();
        var stockMap = await _stockLedgerRepository.GetStockForProductsAsync(businessId, branchId, productIds, warehouseId);

        var packagesEnabled = await _featurePermission.IsPackagesEnabledAsync();
        var taxCfgG = await GetTaxConfigAsync(branchId);
        var result = new List<PosSearchGroupDto>();
        foreach (var p in products)
        {
            var baseUnit = p.Units.FirstOrDefault(u => u.IsBaseUnit) ?? p.Units.FirstOrDefault();
            var noVariantStock = stockMap.TryGetValue($"{p.Id}:0", out var s) ? s : 0m;
            var packageStock = await GetPackageAvailableAsync(p, businessId, branchId, warehouseId);
            if (packageStock.HasValue)
            {
                if (!packagesEnabled)
                    continue; // packages are switched off: not sellable at POS
                noVariantStock = packageStock.Value;
            }

            var group = new PosSearchGroupDto
            {
                ProductId      = p.Id,
                ProductName    = p.ProductName,
                ProductCode    = p.ProductCode,
                CategoryName   = p.Category?.Name ?? string.Empty,
                BrandName      = p.Brand?.Name ?? string.Empty,
                IsVariantEnabled = p.IsVariantEnabled,
                RetailPrice    = p.SellingPrice,
                WholesalePrice = p.WholesalePrice,
                Stock          = noVariantStock,
                AllowNegativeStock = p.AllowNegativeStock,
                IsDiscountAllowed = p.IsDiscountAllowed,
                DiscountType   = p.DiscountType,
                DiscountValue  = p.DiscountValue,
                UseAutoUnitPricing = p.UseAutoUnitPricing,
                HasBatch = p.HasBatch,
                HasExpiry = p.HasExpiry,
                HasRecipe = p.HasRecipe,
                IsKitchenItem = p.IsKitchenItem,
                TaxPercent = taxCfgG.Enabled ? ActiveTaxPercent(p) : 0m,
                Units = p.Units
                    .Where(u => !u.IsDeleted)
                    .Select(u => MapPosProductUnitDto(p, u))
                    .ToList()
            };

            if (p.IsVariantEnabled)
            {
                group.Variants = p.Variants
                    .Where(v => !v.IsDeleted && v.Status)
                    .Select(v =>
                    {
                        var variantStock = stockMap.TryGetValue($"{p.Id}:{v.Id}", out var vs) ? vs : 0m;
                        // Find barcode for this variant
                        var barcode = p.Barcodes
                            .FirstOrDefault(b => b.ProductVariantId == v.Id && !b.IsDeleted)?.BarcodeValue
                            ?? string.Empty;

                        decimal retailPrice  = v.SellingPriceOverride ?? (p.SellingPrice + v.AdditionalPrice);
                        decimal whlsPrice    = p.WholesalePrice + v.AdditionalPrice;

                        return new PosSearchVariantRowDto
                        {
                            VariantId     = v.Id,
                            VariantName   = v.VariantName,
                            Size          = v.Size,
                            Color         = v.Color,
                            SKU           = v.SKU,
                            Barcode       = barcode,
                            RetailPrice   = retailPrice,
                            WholesalePrice = whlsPrice,
                            Stock         = variantStock
                        };
                    }).ToList();
            }

            result.Add(group);
        }

        return result;
    }

    public async Task<List<PosCustomerDto>> SearchCustomersAsync(string query, int businessId, int branchId)
    {
        var customers = await _salesRepository.SearchCustomersAsync(query, businessId, branchId, 10);
        return customers.Select(c => new PosCustomerDto
        {
            Id = c.Id,
            Name = c.Name,
            Phone = c.Phone ?? string.Empty,
            Email = c.Email ?? string.Empty
        }).ToList();
    }

    public async Task<PagedResultDto<SaleInvoiceListDto>> GetSaleInvoicesPagedAsync(SaleInvoiceFilterDto filter)
    {
        var paged = await _salesRepository.GetPagedAsync(
            filter.BusinessId, filter.BranchId, filter.Page, filter.PageSize,
            filter.Search, filter.Status, filter.DateFrom, filter.DateTo);

        var invoiceIds = paged.Data.Select(inv => inv.Id).ToList();
        var paidMap = await _invoicePaymentService.GetPaidTotalsForSaleInvoicesAsync(
            invoiceIds, filter.BusinessId, filter.BranchId);

        return new PagedResultDto<SaleInvoiceListDto>
        {
            Data = paged.Data.Select(inv =>
            {
                var paid = paidMap.GetValueOrDefault(inv.Id, inv.PaidAmount);
                return new SaleInvoiceListDto
                {
                    Id            = inv.Id,
                    InvoiceNo     = inv.InvoiceNo,
                    CustomerName  = inv.Customer?.Name,
                    CustomerPhone = inv.Customer?.Phone,
                    WarehouseName = inv.Warehouse?.Name ?? string.Empty,
                    SaleDate      = inv.SaleDate,
                    GrandTotal    = inv.GrandTotal,
                    PaidAmount    = paid,
                    PaymentMethod = inv.PaymentMethod.ToString(),
                    IsCreditSale  = inv.IsCreditSale,
                    Status        = inv.Status,
                    CashierName   = inv.CashierName,
                    ItemCount     = inv.Items.Count(i => !i.IsDeleted),
                    CreatedAt   = inv.CreatedAt,
                    VoidedAt      = inv.VoidedAt,
                    BranchId      = inv.BranchId,
                    WarehouseId   = inv.WarehouseId,
                    CustomerId    = inv.CustomerId
                };
            }).ToList(),
            TotalRecords = paged.TotalRecords,
            TotalPages   = paged.TotalPages,
            CurrentPage  = paged.CurrentPage
        };
    }

    public async Task<SaleInvoiceDto> CreateSaleInvoiceAsync(CreateSaleInvoiceDto dto)
    {
        ValidateInvoiceDto(dto.BranchId, dto.WarehouseId, dto.Items);
        ValidateCreditSale(dto.IsCreditSale, dto.CustomerId);
        ValidateDiscountInput(dto.Items, dto.DiscountAmount);

        var resolvedItems = await ResolveSaleItemsAsync(dto.Items, dto.PricingType, dto.BusinessId, dto.BranchId);

        var batchAllocation = await _medicalBatchService.AllocateForSaleAsync(
            dto.BusinessId,
            dto.BranchId,
            dto.WarehouseId,
            resolvedItems.Select(i => new SaleBatchRequestLine
            {
                KeepLinePrice = dto.PricingType == PricingType.Wholesale,
                ProductId = i.ProductId,
                VariantId = i.VariantId,
                ProductName = i.ProductName,
                UnitId = i.UnitId,
                Quantity = i.Quantity,
                ConversionFactor = i.ConversionFactor,
                BaseQuantity = i.BaseQuantity,
                UnitPrice = i.UnitPrice,
                DiscountPercent = i.DiscountPercent,
                DiscountAmount = i.DiscountAmount,
                TaxPercent = i.TaxPercent,
                ItemNote = i.ItemNote,
                ProductBatchId = i.ProductBatchId
            }).ToList());

        var batchedItems = batchAllocation.Lines.Select(a => new ResolvedSaleLineItem(
            a.ProductId,
            a.ProductName,
            a.VariantId,
            a.UnitId,
            a.Quantity,
            a.ConversionFactor,
            a.BaseQuantity,
            a.UnitPrice,
            a.DiscountPercent,
            a.DiscountAmount,
            a.TaxPercent,
            a.ItemNote,
            a.ProductBatchId,
            a.BatchNo,
            a.ExpiryDate)).ToList();

        var stockEnabled = await _featurePermission.IsStockEnabledAsync();

        if (stockEnabled)
        {
            var stockRequirements = await BuildStockRequirementsAsync(dto.BusinessId, dto.BranchId, batchedItems);
            await _stockValidationService.ValidateAvailabilityAsync(
                dto.BusinessId, dto.BranchId, dto.WarehouseId, stockRequirements);
        }

        var invoice = BuildInvoice(string.Empty, dto, batchedItems, (await GetTaxConfigAsync(dto.BranchId)).Inclusive);
        ValidateDiscountTotals(invoice.Items, dto.DiscountAmount);
        await EnsurePaidInFullAsync(invoice, dto.PaidAmount);
        // Numbered only once the bill is accepted, so a rejected one does not use up a number.
        invoice.InvoiceNo = await GenerateInvoiceNoAsync(dto.BranchId);
        invoice.Status = SaleInvoiceStatus.Completed;

        if (stockEnabled)
        {
            var stockRequirements = await BuildStockRequirementsAsync(dto.BusinessId, dto.BranchId, batchedItems);
            await _stockValidationService.ExecuteWithStockLockAsync(async () =>
            {
                await _stockValidationService.ValidateAvailabilityAsync(
                    dto.BusinessId, dto.BranchId, dto.WarehouseId, stockRequirements);

                await _salesRepository.AddAsync(invoice);
                await _salesRepository.SaveChangesAsync();

                await _medicalBatchService.ConsumeAllocatedAsync(batchAllocation.Lines);

                await PostSaleStockOutAsync(invoice, dto.BusinessId, dto.BranchId, corrected: false);

                await _stockLedgerRepository.SaveChangesAsync();

                await _accountingIntegration.PostSaleAsync(invoice, stockModuleEnabled: true);
            });
        }
        else
        {
            await _accountingRepository.RunInTransactionAsync(async () =>
            {
                await _salesRepository.AddAsync(invoice);
                await _salesRepository.SaveChangesAsync();
                await _medicalBatchService.ConsumeAllocatedAsync(batchAllocation.Lines);
                await _accountingIntegration.PostSaleAsync(invoice, stockModuleEnabled: false);
            });
        }

        if (stockEnabled)
        {
            await _lowStockAlertService.EvaluateAfterStockChangeAsync(
                dto.BusinessId,
                dto.BranchId,
                invoice.Items
                    .Where(i => !i.IsDeleted)
                    .Select(i => new StockChangeItem(i.ProductId, i.VariantId, invoice.WarehouseId)));
        }

        if (!invoice.IsCreditSale)
        {
            var (cash, card) = ResolvePaymentAmounts(invoice);
            try
            {
                await _invoicePaymentService.RecordPosSalePaymentsAsync(invoice);
            }
            catch
            {
                invoice.PaidAmount = cash + card > 0 ? cash + card : invoice.GrandTotal;
                await _salesRepository.UpdatePaidAmountAsync(invoice.Id, dto.BusinessId, dto.BranchId, invoice.PaidAmount);
            }
        }

        try
        {
            await _kitchenOrderService.CompleteForSaleAsync(invoice, dto.KitchenOrderId);
        }
        catch
        {
            // Kitchen settlement is optional — never fail the completed sale.
        }

        if (dto.TableOrderId is > 0)
        {
            try
            {
                await _tableManagementService.SettleOrderForSaleAsync(
                    dto.TableOrderId.Value, invoice.Id, dto.BusinessId, dto.BranchId);
            }
            catch
            {
                // Table settle is optional — never fail the completed sale.
            }
        }

        var created = await _salesRepository.GetByIdAsync(invoice.Id, dto.BusinessId, dto.BranchId);
        return await MapInvoiceDtoAsync(created!);
    }

    public async Task<SaleInvoiceDto> HoldBillAsync(HoldBillDto dto)
    {
        if (dto.BranchId <= 0) throw new InvalidOperationException("BranchId is required.");
        if (dto.Items == null || dto.Items.Count == 0) throw new InvalidOperationException("At least one item is required.");
        ValidateDiscountInput(dto.Items, dto.DiscountAmount);

        var invoiceNo = await GenerateInvoiceNoAsync(dto.BranchId);
        var createDto = new CreateSaleInvoiceDto
        {
            CustomerId = dto.CustomerId,
            WarehouseId = dto.WarehouseId,
            PricingType = dto.PricingType,
            DiscountAmount = dto.DiscountAmount,
            Notes = dto.Notes,
            BusinessId = dto.BusinessId,
            BranchId = dto.BranchId,
            Items = dto.Items
        };

        var resolvedItems = await ResolveSaleItemsAsync(dto.Items, dto.PricingType, dto.BusinessId, dto.BranchId);
        if (await _featurePermission.IsStockEnabledAsync())
        {
            var stockRequirements = await BuildStockRequirementsAsync(dto.BusinessId, dto.BranchId, resolvedItems);
            await _stockValidationService.ValidateAvailabilityAsync(
                dto.BusinessId, dto.BranchId, dto.WarehouseId, stockRequirements);
        }

        var invoice = BuildInvoice(invoiceNo, createDto, resolvedItems, (await GetTaxConfigAsync(dto.BranchId)).Inclusive);
        ValidateDiscountTotals(invoice.Items, createDto.DiscountAmount);
        invoice.Status = SaleInvoiceStatus.Held;
        invoice.HeldNote = dto.HeldNote;

        await _salesRepository.AddAsync(invoice);
        await _salesRepository.SaveChangesAsync();

        var created = await _salesRepository.GetByIdAsync(invoice.Id, dto.BusinessId, dto.BranchId);
        return await MapInvoiceDtoAsync(created!);
    }

    public async Task<List<SaleInvoiceDto>> GetHeldBillsAsync(int businessId, int branchId)
    {
        var bills = await _salesRepository.GetHeldBillsAsync(businessId, branchId);
        var result = new List<SaleInvoiceDto>();
        foreach (var bill in bills)
            result.Add(await MapInvoiceDtoAsync(bill));
        return result;
    }

    public async Task<SaleInvoiceDto?> GetInvoiceByIdAsync(int id, int businessId, int branchId)
    {
        var invoice = await _salesRepository.GetByIdAsync(id, businessId, branchId);
        return invoice == null ? null : await MapInvoiceDtoAsync(invoice);
    }

    public async Task CancelHeldBillAsync(int id, int businessId, int branchId)
    {
        var invoice = await _salesRepository.GetByIdAsync(id, businessId, branchId);
        if (invoice == null) throw new InvalidOperationException("Invoice not found.");
        if (invoice.Status != SaleInvoiceStatus.Held)
            throw new InvalidOperationException("Only held bills can be cancelled.");

        invoice.Status = SaleInvoiceStatus.Cancelled;
        await _salesRepository.SaveChangesAsync();
    }

    // ─── Helpers ──────────────────────────────────────────────────────────────

    private Task<string> GenerateInvoiceNoAsync(int branchId)
        => _codeGenerator.GenerateAsync(CodeModuleNames.SalesInvoice, branchId);

    private static SaleInvoice BuildInvoice(string invoiceNo, CreateSaleInvoiceDto dto, List<ResolvedSaleLineItem> resolvedItems, bool taxInclusive)
    {
        var invoice = new SaleInvoice
        {
            InvoiceNo = invoiceNo,
            CustomerId = dto.CustomerId,
            WarehouseId = dto.WarehouseId,
            SaleDate = DateTime.UtcNow,
            PricingType = dto.PricingType,
            PaymentMethod = dto.PaymentMethod,
            PaidAmount = dto.IsCreditSale ? 0 : dto.PaidAmount,
            CashAmount = dto.CashAmount,
            CardAmount = dto.CardAmount,
            Notes = dto.Notes,
            CashierName = dto.CashierName,
            WaiterId = dto.WaiterId is > 0 ? dto.WaiterId : null,
            WaiterName = string.IsNullOrWhiteSpace(dto.WaiterName) ? null : dto.WaiterName.Trim(),
            IsCreditSale = dto.IsCreditSale,
            TableOrderId = dto.TableOrderId is > 0 ? dto.TableOrderId : null,
            BusinessId = dto.BusinessId,
            BranchId = dto.BranchId
        };

        if (dto.IsCreditSale)
        {
            invoice.PaidAmount = 0;
            invoice.CashAmount = 0;
            invoice.CardAmount = 0;
            invoice.ReturnAmount = 0;
        }

        decimal subTotal = 0;
        decimal totalDiscount = 0;
        decimal totalTax = 0;

        foreach (var i in resolvedItems)
        {
            var lineDiscount = i.DiscountAmount > 0
                ? i.DiscountAmount
                : i.DiscountPercent > 0 ? i.UnitPrice * i.Quantity * i.DiscountPercent / 100 : 0;

            var grossLine = i.UnitPrice * i.Quantity;
            var netAfterDiscount = grossLine - lineDiscount;
            var (lineTax, lineTotal) = SaleTaxCalculator.ForLine(netAfterDiscount, i.TaxPercent, taxInclusive);

            subTotal += grossLine;
            totalDiscount += lineDiscount;
            totalTax += lineTax;

            invoice.Items.Add(new SaleInvoiceItem
            {
                ProductId        = i.ProductId,
                VariantId        = i.VariantId,
                UnitId           = i.UnitId,
                Quantity         = i.Quantity,
                ConversionFactor = i.ConversionFactor,
                BaseQuantity     = i.BaseQuantity,
                UnitPrice        = i.UnitPrice,
                DiscountPercent  = i.DiscountPercent,
                DiscountAmount   = lineDiscount,
                TaxPercent       = i.TaxPercent,
                TaxAmount        = lineTax,
                LineTotal        = lineTotal,
                ItemNote         = i.ItemNote,
                ProductBatchId   = i.ProductBatchId,
                BatchNo          = i.BatchNo,
                ExpiryDate       = i.ExpiryDate,
                BusinessId       = dto.BusinessId,
                BranchId         = dto.BranchId
            });
        }

        // Apply overall bill discount on top of line discounts
        totalDiscount += dto.DiscountAmount;

        invoice.SubTotal = subTotal;
        invoice.DiscountAmount = totalDiscount;
        invoice.TaxAmount = totalTax;
        invoice.GrandTotal = subTotal - totalDiscount + (taxInclusive ? 0m : totalTax);
        invoice.ReturnAmount = dto.IsCreditSale
            ? 0
            : dto.PaidAmount > invoice.GrandTotal
                ? dto.PaidAmount - invoice.GrandTotal
                : 0;

        return invoice;
    }

    private static void ValidateCreditSale(bool isCreditSale, int? customerId)
    {
        if (isCreditSale && (!customerId.HasValue || customerId.Value <= 0))
            throw new InvalidOperationException("Customer is required for credit sales.");
    }

    private async Task ValidateStockAvailabilityFromResolvedAsync(
        int businessId, int branchId, int warehouseId, List<ResolvedSaleLineItem> items)
    {
        if (!await _featurePermission.IsStockEnabledAsync())
            return;

        var requirements = await BuildStockRequirementsAsync(businessId, branchId, items);
        await _stockValidationService.ValidateAvailabilityAsync(businessId, branchId, warehouseId, requirements);
    }

    private async Task<List<StockRequirement>> BuildStockRequirementsAsync(
        int businessId, int branchId, List<ResolvedSaleLineItem> items)
    {
        var productCache = new Dictionary<int, ProductEntity>();
        var requirements = new List<StockRequirement>();
        var recipeEnabled = await _recipeRuntime.IsRecipeManagementEnabledAsync(branchId > 0 ? branchId : null);

        foreach (var item in items)
        {
            if (!productCache.TryGetValue(item.ProductId, out var product))
            {
                product = await _productRepository.GetByIdAsync(item.ProductId, businessId, branchId)
                    ?? throw new InvalidOperationException($"Product {item.ProductId} not found.");
                productCache[item.ProductId] = product;
            }

            // Items that were never given a stock choice (TrackStock null) keep the old rule:
            // service / non-stock types never require stock.
            if (product.TrackStock == null &&
                (product.ProductTypeDefinition?.IsService == true || product.ProductTypeDefinition?.IsStockItem == false))
                continue;

            // Resolve always: it handles recipes (when enabled) and packages (components).
            {
                var resolution = await _recipeRuntime.ResolveForSaleAsync(
                    item.ProductId, item.BaseQuantity, businessId, branchId);
                if (resolution.UseRecipeDeduction)
                {
                    foreach (var line in resolution.IngredientLines)
                    {
                        requirements.Add(new StockRequirement
                        {
                            ProductId = line.ProductId,
                            VariantId = line.VariantId,
                            BaseQuantity = line.BaseQuantity,
                            ProductName = line.ProductName,
                            BaseUnitName = line.BaseUnitName
                        });
                    }
                    continue;
                }
            }

            // The user turned stock tracking off and no recipe applies: nothing to check.
            if (product.TrackStock == false)
                continue;

            var variantName = item.VariantId.HasValue
                ? product.Variants.FirstOrDefault(v => v.Id == item.VariantId && !v.IsDeleted)?.VariantName
                : null;
            var baseUnitName = product.Units.FirstOrDefault(u => u.IsBaseUnit && !u.IsDeleted)?.UnitName ?? "base unit";

            requirements.Add(new StockRequirement
            {
                ProductId = item.ProductId,
                VariantId = item.VariantId,
                BaseQuantity = item.BaseQuantity,
                ProductName = product.ProductName,
                VariantName = variantName,
                BaseUnitName = baseUnitName
            });
        }

        return requirements;
    }

    private async Task ValidateStockAvailabilityAsync(
        int businessId, int branchId, int warehouseId, PricingType pricingType, List<CreateSaleInvoiceItemDto> items)
    {
        var resolved = await ResolveSaleItemsAsync(items, pricingType, businessId, branchId);
        await ValidateStockAvailabilityFromResolvedAsync(businessId, branchId, warehouseId, resolved);
    }

    private sealed record ResolvedSaleLineItem(
        int ProductId,
        string ProductName,
        int? VariantId,
        int UnitId,
        decimal Quantity,
        decimal ConversionFactor,
        decimal BaseQuantity,
        decimal UnitPrice,
        decimal DiscountPercent,
        decimal DiscountAmount,
        decimal TaxPercent,
        string? ItemNote,
        int? ProductBatchId = null,
        string? BatchNo = null,
        DateTime? ExpiryDate = null);

    private async Task<List<ResolvedSaleLineItem>> ResolveSaleItemsAsync(
        List<CreateSaleInvoiceItemDto> items,
        PricingType pricingType,
        int businessId,
        int branchId)
    {
        var unitEnabled = await _featurePermission.IsUnitEnabledAsync();
        var variantEnabled = await _featurePermission.IsVariantEnabledAsync();
        var batchTrackingEnabled = await _medicalBatchService.IsBatchTrackingEnabledAsync(branchId);
        var taxEnabled = (await GetTaxConfigAsync(branchId)).Enabled;
        var productCache = new Dictionary<int, ProductEntity>();
        var batchSaleRateCache = new Dictionary<int, decimal>();
        var resolved = new List<ResolvedSaleLineItem>();

        foreach (var i in items)
        {
            if (!productCache.TryGetValue(i.ProductId, out var product))
            {
                product = await _productRepository.GetByIdAsync(i.ProductId, businessId, branchId)
                    ?? throw new InvalidOperationException($"Product {i.ProductId} not found.");
                productCache[i.ProductId] = product;
            }

            var unit = unitEnabled
                ? product.Units.FirstOrDefault(u => u.Id == i.UnitId && !u.IsDeleted)
                    ?? throw new InvalidOperationException(
                        $"Unit {i.UnitId} is not valid for product '{product.ProductName}'. No conversion mapping exists.")
                : product.Units.FirstOrDefault(u => u.IsBaseUnit && !u.IsDeleted)
                    ?? product.Units.FirstOrDefault(u => !u.IsDeleted)
                    ?? throw new InvalidOperationException(
                        $"Product '{product.ProductName}' has no base unit configured.");

            if (unitEnabled)
                UnitConversionHelper.ValidateConversionFactor(unit.IsBaseUnit, unit.ConversionFactor, unit.UnitName);

            ProductVariant? variant = null;
            int? variantId = null;
            if (variantEnabled)
                (variant, variantId) = ResolveProductVariant(product, i.VariantId);

            var conversionFactor = unitEnabled ? unit.ConversionFactor : 1m;
            var unitPrice = _unitPricingService.GetEffectiveSellingPrice(product, unit, variant, pricingType);

            // Medical: prefer batch SaleRate (per base × unit factor) when batch+expiry product flags apply.
            if (pricingType != PricingType.Wholesale
                && batchTrackingEnabled
                && product.HasBatch
                && product.HasExpiry
                && i.ProductBatchId is int batchId
                && batchId > 0)
            {
                if (!batchSaleRateCache.TryGetValue(batchId, out var saleRate))
                {
                    var batches = await _medicalBatchService.ListAvailableAsync(
                        businessId, branchId, product.Id, variantId, includeExpired: true);
                    foreach (var b in batches)
                        batchSaleRateCache[b.Id] = b.SaleRate;
                    saleRate = batchSaleRateCache.GetValueOrDefault(batchId);
                }

                if (saleRate > 0)
                    unitPrice = _unitPricingService.GetEffectiveBatchSellingPrice(saleRate, unit);
            }

            resolved.Add(new ResolvedSaleLineItem(
                i.ProductId,
                product.ProductName,
                variantId,
                unit.Id,
                i.Quantity,
                conversionFactor,
                unitEnabled
                    ? UnitConversionHelper.ToBaseQuantity(i.Quantity, conversionFactor)
                    : i.Quantity,
                unitPrice,
                i.DiscountPercent,
                i.DiscountAmount,
                taxEnabled ? ActiveTaxPercent(product) : 0m, // server-side: client-sent tax is ignored
                i.ItemNote,
                i.ProductBatchId));
        }

        return resolved;
    }

    private static (ProductVariant? Variant, int? VariantId) ResolveProductVariant(
        ProductEntity product, int? requestedVariantId)
    {
        var activeVariants = product.Variants.Where(v => !v.IsDeleted && v.Status).ToList();
        var hasVariants = product.IsVariantEnabled || activeVariants.Count > 0;

        if (!hasVariants)
            return (null, null);

        if (requestedVariantId.HasValue)
        {
            var matched = activeVariants.FirstOrDefault(v => v.Id == requestedVariantId.Value)
                ?? throw new InvalidOperationException(
                    $"Variant {requestedVariantId} is not valid for product '{product.ProductName}'.");
            return (matched, matched.Id);
        }

        var fallback = activeVariants.FirstOrDefault()
            ?? throw new InvalidOperationException(
                $"Product '{product.ProductName}' requires a variant selection.");

        return (fallback, fallback.Id);
    }

    private PosProductUnitDto MapPosProductUnitDto(ProductEntity product, ProductUnit unit)
    {
        return new PosProductUnitDto
        {
            UnitId = unit.Id,
            UnitName = unit.UnitName,
            SellingPrice = _unitPricingService.GetEffectiveSellingPrice(product, unit, null, PricingType.Retail),
            WholesalePrice = _unitPricingService.GetEffectiveWholesalePrice(product, unit),
            ConversionFactor = unit.ConversionFactor,
            IsBaseUnit = unit.IsBaseUnit,
            IsDefaultSaleUnit = unit.IsDefaultSaleUnit
        };
    }

    private PosProductLookupDto MapProductToLookup(
        ProductEntity product, ProductBarcode? matchedBarcode, string barcodeValue, decimal stock, bool taxEnabled = false)
    {
        var matchedVariant = matchedBarcode?.ProductVariantId.HasValue == true
            ? product.Variants.FirstOrDefault(v => v.Id == matchedBarcode.ProductVariantId)
            : null;

        // Barcode-matched unit wins; otherwise pre-select the product's default sale unit
        // (falls back to the base unit, then the first available unit).
        var matchedUnit = matchedBarcode?.ProductUnitId.HasValue == true
            ? product.Units.FirstOrDefault(u => u.Id == matchedBarcode.ProductUnitId)
            : product.Units.FirstOrDefault(u => u.IsDefaultSaleUnit && !u.IsDeleted)
                ?? product.Units.FirstOrDefault(u => u.IsBaseUnit && !u.IsDeleted)
                ?? product.Units.FirstOrDefault(u => !u.IsDeleted);

        var baseUnit = product.Units.FirstOrDefault(u => u.IsBaseUnit && !u.IsDeleted)
            ?? product.Units.FirstOrDefault(u => !u.IsDeleted);

        decimal retailPrice = matchedUnit != null
            ? _unitPricingService.GetEffectiveSellingPrice(product, matchedUnit, matchedVariant, PricingType.Retail)
            : matchedVariant?.SellingPriceOverride ?? product.SellingPrice;

        decimal wholesalePrice = matchedUnit != null
            ? _unitPricingService.GetEffectiveWholesalePrice(product, matchedUnit)
            : product.WholesalePrice;

        return new PosProductLookupDto
        {
            ProductId = product.Id,
            ProductName = product.ProductName,
            ProductCode = product.ProductCode,
            SKU = product.SKU,
            IsVariantEnabled = product.IsVariantEnabled,
            IsDiscountAllowed = product.IsDiscountAllowed,
            DiscountType = product.DiscountType,
            DiscountValue = product.DiscountValue,
            UseAutoUnitPricing = product.UseAutoUnitPricing,
            Barcode = barcodeValue,
            RetailPrice = retailPrice,
            WholesalePrice = wholesalePrice,
            MatchedUnitId = matchedUnit?.Id,
            MatchedUnitName = matchedUnit?.UnitName ?? string.Empty,
            MatchedUnitConversionFactor = matchedUnit?.ConversionFactor ?? 1,
            MatchedVariantId = matchedVariant?.Id,
            MatchedVariantName = matchedVariant?.VariantName,
            MatchedVariantSize = matchedVariant?.Size,
            MatchedVariantColor = matchedVariant?.Color,
            MatchedVariantSellingPrice = matchedVariant?.SellingPriceOverride,
            Stock = stock,
            AllowNegativeStock = product.AllowNegativeStock,
            BaseUnitName = baseUnit?.UnitName ?? string.Empty,
            HasBatch = product.HasBatch,
            HasExpiry = product.HasExpiry,
            HasRecipe = product.HasRecipe,
            IsKitchenItem = product.IsKitchenItem,
            TaxPercent = taxEnabled ? ActiveTaxPercent(product) : 0m,
            AvailableUnits = product.Units
                .Where(u => !u.IsDeleted)
                .Select(u => MapPosProductUnitDto(product, u))
                .ToList(),
            AvailableVariants = product.Variants
                .Where(v => !v.IsDeleted && v.Status)
                .Select(v => new PosProductVariantDto
                {
                    VariantId = v.Id,
                    VariantName = v.VariantName,
                    Size = v.Size,
                    Color = v.Color,
                    SKU = v.SKU,
                    SellingPriceOverride = v.SellingPriceOverride ?? (product.SellingPrice + v.AdditionalPrice),
                    AdditionalPrice = v.AdditionalPrice
                }).ToList()
        };
    }

    /// <summary>
    /// Stock-out for a completed sale. Each line follows its own product rule:
    /// recipe item (own stock off) -> raw materials go out; own-stock item -> its own stock goes out;
    /// not tracked and no recipe -> nothing. Used by both new sales and corrected (edited) sales.
    /// </summary>
    private async Task PostSaleStockOutAsync(SaleInvoice invoice, int businessId, int branchId, bool corrected)
    {
        foreach (var item in invoice.Items.Where(i => !i.IsDeleted))
        {
            var resolution = await _recipeRuntime.ResolveForSaleAsync(
                item.ProductId, item.BaseQuantity, businessId, branchId);

            if (resolution.UseRecipeDeduction)
            {
                await _recipeRuntime.DeductIngredientStockAsync(
                    businessId, branchId, invoice.WarehouseId,
                    invoice.Id, invoice.InvoiceNo, invoice.SaleDate,
                    resolution.IngredientLines);
                continue;
            }

            var product = await _productRepository.GetByIdAsync(item.ProductId, businessId, branchId);
            if (SkipsOwnStock(product))
                continue;

            await _stockLedgerRepository.AddAsync(CreateSaleStockLedgerEntry(
                item, invoice.WarehouseId, invoice.Id, invoice.InvoiceNo, invoice.SaleDate,
                businessId, branchId, corrected));
        }
    }

    /// <summary>True when selling this product must not move its own stock.</summary>
    private static bool SkipsOwnStock(ProductEntity? product)
    {
        if (product == null)
            return false;

        if (product.TrackStock.HasValue)
            return product.TrackStock.Value == false;

        // Not chosen yet: legacy rule from the product type.
        return product.ProductTypeDefinition?.IsService == true
            || product.ProductTypeDefinition?.IsStockItem == false;
    }

    private static StockLedger CreateSaleStockLedgerEntry(
        SaleInvoiceItem item,
        int warehouseId,
        int invoiceId,
        string invoiceNo,
        DateTime saleDate,
        int businessId,
        int branchId,
        bool corrected = false)
    {
        return new StockLedger
        {
            ProductId = item.ProductId,
            VariantId = item.VariantId,
            WarehouseId = warehouseId,
            Type = StockLedgerType.SaleEntry,
            ReferenceId = invoiceId,
            QuantityInBaseUnit = -item.BaseQuantity,
            UnitId = item.UnitId,
            UnitQuantity = item.Quantity,
            UnitPrice = item.UnitPrice,
            TotalAmount = item.LineTotal,
            Date = saleDate,
            Remarks = corrected
                ? $"Sale (Corrected) — Invoice: {invoiceNo}"
                : $"Sale — Invoice: {invoiceNo}",
            BusinessId = businessId,
            BranchId = branchId
        };
    }

    private static void ValidateInvoiceDto(int branchId, int warehouseId, List<CreateSaleInvoiceItemDto> items)
    {
        if (branchId <= 0) throw new InvalidOperationException("BranchId is required.");
        if (warehouseId <= 0) throw new InvalidOperationException("WarehouseId is required.");
        if (items == null || items.Count == 0) throw new InvalidOperationException("At least one item is required.");
        foreach (var item in items)
        {
            if (item.ProductId <= 0) throw new InvalidOperationException("ProductId is required for all items.");
            if (item.UnitId <= 0) throw new InvalidOperationException("UnitId is required for all items.");
            if (item.Quantity <= 0) throw new InvalidOperationException("Quantity must be greater than zero.");
        }
    }

    private async Task EnsureNoReturnsAsync(int invoiceId, int businessId, int branchId)
    {
        if (await _returnRepository.HasReturnsAsync(ReturnType.Sale, invoiceId, businessId, branchId))
            throw new InvalidOperationException("Items from this invoice have been returned, so it can no longer be edited or voided.");
    }

    private static void ValidateDiscountInput(List<CreateSaleInvoiceItemDto> items, decimal billDiscount)
    {
        if (billDiscount < 0 || items.Any(i => i.DiscountAmount < 0 || i.DiscountPercent < 0))
            throw new InvalidOperationException("Discount cannot be negative.");
        if (items.Any(i => i.DiscountPercent > 100))
            throw new InvalidOperationException("Discount cannot be more than 100%.");
    }

    private static void ValidateDiscountTotals(IEnumerable<SaleInvoiceItem> lines, decimal billDiscount)
    {
        const decimal rounding = 0.05m;
        decimal afterLineDiscounts = 0;
        foreach (var line in lines)
        {
            var gross = line.UnitPrice * line.Quantity;
            if (line.DiscountAmount > gross + rounding)
                throw new InvalidOperationException("Item discount cannot be more than the item amount.");
            afterLineDiscounts += gross - line.DiscountAmount;
        }

        if (billDiscount > afterLineDiscounts + rounding)
            throw new InvalidOperationException("Bill discount cannot be more than the bill amount.");
    }

    /// <summary>A walk-in (or unnamed) buyer cannot owe money: there is nobody to collect it from.</summary>
    private async Task EnsurePaidInFullAsync(SaleInvoice invoice, decimal paidAmount)
    {
        // The screen may round the total differently by a few paisa.
        const decimal rounding = 0.5m;
        var tendered = invoice.CashAmount + invoice.CardAmount;
        if (tendered <= 0)
            tendered = paidAmount;

        var customer = invoice.CustomerId is > 0
            ? await _customerRepository.GetByIdAsync(invoice.CustomerId.Value, invoice.BusinessId, invoice.BranchId)
            : null;

        if (invoice.IsCreditSale)
        {
            if (customer?.IsWalkIn == true)
                throw new InvalidOperationException("Credit sale needs a named customer, not Walk-In.");
            return;
        }

        if (tendered + rounding >= invoice.GrandTotal || customer is { IsWalkIn: false })
            return;

        throw new InvalidOperationException(
            $"Payment received ({tendered:N2}) is less than the total ({invoice.GrandTotal:N2}). Take full payment or select a customer.");
    }

    private static (decimal Cash, decimal Card) ResolvePaymentAmounts(SaleInvoice inv)
    {
        var cash = inv.CashAmount;
        var card = inv.CardAmount;

        if (cash <= 0 && card <= 0 && inv.PaidAmount > 0)
        {
            switch (inv.PaymentMethod)
            {
                case SalePaymentMethod.Cash:
                    cash = inv.PaidAmount;
                    break;
                case SalePaymentMethod.Card:
                    card = inv.PaidAmount;
                    break;
                case SalePaymentMethod.Mixed when inv.CashAmount > 0 || inv.CardAmount > 0:
                    cash = inv.CashAmount;
                    card = inv.CardAmount;
                    break;
                case SalePaymentMethod.Mixed:
                    cash = inv.PaidAmount;
                    break;
            }
        }

        if (cash <= 0 && card <= 0 && inv.GrandTotal > 0)
        {
            switch (inv.PaymentMethod)
            {
                case SalePaymentMethod.Card:
                    card = inv.GrandTotal;
                    break;
                case SalePaymentMethod.Mixed:
                    cash = inv.CashAmount > 0 || inv.CardAmount > 0 ? inv.CashAmount : inv.GrandTotal;
                    card = inv.CardAmount;
                    break;
                default:
                    cash = inv.GrandTotal;
                    break;
            }
        }

        return (cash, card);
    }

    // ─── Mapping ──────────────────────────────────────────────────────────────

    private async Task<SaleInvoiceDto> MapInvoiceDtoAsync(SaleInvoice inv)
    {
        var paid = await _invoicePaymentService.GetTotalPaidForSaleInvoiceAsync(inv.Id, inv.BusinessId, inv.BranchId);
        return MapInvoiceDto(inv, paid);
    }

    private static SaleInvoiceDto MapInvoiceDto(SaleInvoice inv, decimal? paidAmount = null) => new()
    {
        Id = inv.Id,
        InvoiceNo = inv.InvoiceNo,
        CustomerId = inv.CustomerId,
        CustomerName = inv.Customer?.Name,
        CustomerPhone = inv.Customer?.Phone,
        WarehouseId = inv.WarehouseId,
        WarehouseName = inv.Warehouse?.Name ?? string.Empty,
        SaleDate = inv.SaleDate,
        SubTotal = inv.SubTotal,
        DiscountAmount = inv.DiscountAmount,
        TaxAmount = inv.TaxAmount,
        GrandTotal = inv.GrandTotal,
        PaidAmount = paidAmount ?? inv.PaidAmount,
        BalanceDue = inv.GrandTotal - (paidAmount ?? inv.PaidAmount),
        ReturnAmount = inv.ReturnAmount,
        PaymentMethod = inv.PaymentMethod,
        CashAmount = inv.CashAmount,
        CardAmount = inv.CardAmount,
        Status = inv.Status,
        PricingType = inv.PricingType,
        Notes = inv.Notes,
        HeldNote = inv.HeldNote,
        CashierName  = inv.CashierName,
        WaiterId     = inv.WaiterId,
        WaiterName   = inv.WaiterName,
        VoidedAt     = inv.VoidedAt,
        VoidedByName = inv.VoidedByName,
        IsCreditSale = inv.IsCreditSale,
        TableOrderId = inv.TableOrderId,
        TableName    = inv.TableOrder?.Table?.Name,
        BranchId      = inv.BranchId,
        BranchName    = inv.Branch?.Name ?? string.Empty,
        BranchAddress = inv.Branch?.Address ?? string.Empty,
        BranchPhone   = inv.Branch?.Phone ?? string.Empty,
        BranchEmail   = inv.Branch?.Email ?? string.Empty,
        CreatedAt  = inv.CreatedAt,
        Items = inv.Items
            .Where(i => !i.IsDeleted)
            .Select(i => new SaleInvoiceItemDto
            {
                Id               = i.Id,
                ProductId        = i.ProductId,
                ProductName      = i.Product?.ProductName ?? string.Empty,
                ProductCode      = i.Product?.ProductCode ?? string.Empty,
                VariantId        = i.VariantId,
                VariantName      = i.Variant?.VariantName,
                VariantSize      = i.Variant?.Size,
                VariantColor     = i.Variant?.Color,
                UnitId           = i.UnitId,
                UnitName         = i.Unit?.UnitName ?? string.Empty,
                Quantity         = i.Quantity,
                ConversionFactor = i.ConversionFactor,
                BaseQuantity     = i.BaseQuantity,
                UnitPrice        = i.UnitPrice,
                DiscountPercent  = i.DiscountPercent,
                DiscountAmount   = i.DiscountAmount,
                TaxPercent       = i.TaxPercent,
                TaxAmount        = i.TaxAmount,
                LineTotal        = i.LineTotal,
                ItemNote         = i.ItemNote,
                ProductBatchId   = i.ProductBatchId,
                BatchNo          = i.BatchNo,
                ExpiryDate       = i.ExpiryDate
            }).ToList()
    };

    // ─── Transaction Correction ────────────────────────────────────────────────

    public async Task<SaleInvoiceDto> VoidSaleInvoiceAsync(int id, VoidSaleInvoiceDto dto)
    {
        var stockEnabled = await _featurePermission.IsStockEnabledAsync();
        var stockChanges = new List<StockChangeItem>();

        await _stockLedgerRepository.RunInSerializableTransactionAsync(async () =>
        {
            // A retry must not reuse rows changed by the failed attempt.
            _stockLedgerRepository.ClearTracking();

            var invoice = await _salesRepository.GetByIdAsync(id, dto.BusinessId, dto.BranchId)
                ?? throw new InvalidOperationException("Invoice not found.");

            if (invoice.Status != SaleInvoiceStatus.Completed)
                throw new InvalidOperationException(
                    $"Only completed invoices can be voided. Current status: {invoice.Status}.");

            await EnsureNoReturnsAsync(id, dto.BusinessId, dto.BranchId);

            await _accountingIntegration.ReverseTransactionAsync(
                id, GlTransactionType.Sale, $"Void — {invoice.InvoiceNo}");

            // Load the original SaleEntry ledger records for this invoice
            if (stockEnabled)
            {
                var originalEntries = await _stockLedgerRepository.GetByReferenceAsync(
                    id, dto.BusinessId, dto.BranchId, StockLedgerType.SaleEntry);

                // Create reversal entries — positive qty returns stock to warehouse
                var reversals = originalEntries.Select(e => new StockLedger
                {
                    ProductId          = e.ProductId,
                    VariantId          = e.VariantId,
                    WarehouseId        = e.WarehouseId,
                    Type               = StockLedgerType.SaleReversal,
                    ReferenceId        = id,
                    QuantityInBaseUnit = -e.QuantityInBaseUnit,
                    UnitId             = e.UnitId,
                    UnitQuantity       = e.UnitQuantity.HasValue ? -e.UnitQuantity.Value : null,
                    UnitPrice          = e.UnitPrice,
                    TotalAmount        = e.TotalAmount,
                    Date               = DateTime.UtcNow,
                    Remarks            = $"Void of Sale — Invoice: {invoice.InvoiceNo}" +
                                         (string.IsNullOrWhiteSpace(dto.Reason) ? "" : $" | Reason: {dto.Reason}"),
                    BusinessId         = dto.BusinessId,
                    BranchId           = dto.BranchId
                }).ToList();

                await _stockLedgerRepository.AddRangeAsync(reversals);
                stockChanges.Clear();
                stockChanges.AddRange(reversals.Select(r => new StockChangeItem(r.ProductId, r.VariantId, r.WarehouseId)));
                await _stockLedgerRepository.SaveChangesAsync();

                await _medicalBatchService.RestoreSaleBatchesAsync(invoice.Items);
            }

            invoice.Status       = SaleInvoiceStatus.Voided;
            invoice.VoidedAt     = DateTime.UtcNow;
            invoice.VoidedByName = dto.VoidedByName;

            await _salesRepository.SaveChangesAsync();
            await _invoicePaymentService.RemovePosSalePaymentsAsync(id, dto.BusinessId, dto.BranchId);
        });

        if (stockEnabled)
        {
            await _lowStockAlertService.EvaluateAfterStockChangeAsync(
                dto.BusinessId, dto.BranchId, stockChanges);
        }

        var result = await _salesRepository.GetByIdAsync(id, dto.BusinessId, dto.BranchId);
        return await MapInvoiceDtoAsync(result!);
    }

    /// <summary>
    /// A line that was already sold keeps the price, tax rate and batch it was sold with; only new lines
    /// take today's price. Returns the positions of the lines that kept their old price.
    /// </summary>
    private static HashSet<int> KeepSoldPrices(
        List<ResolvedSaleLineItem> items, List<SaleInvoiceItem> oldLines, bool samePricingType)
    {
        var kept = new HashSet<int>();
        if (!samePricingType)
            return kept;

        var unmatched = oldLines.ToList();
        for (var index = 0; index < items.Count; index++)
        {
            var item = items[index];
            var old = unmatched.FirstOrDefault(o =>
                o.ProductId == item.ProductId && o.VariantId == item.VariantId && o.UnitId == item.UnitId);
            if (old == null)
                continue;

            unmatched.Remove(old);
            kept.Add(index);

            // The old batch is only forced when the quantity still fits what was just returned to it.
            var keepBatch = item.BaseQuantity <= old.BaseQuantity
                && !(old.ExpiryDate.HasValue && old.ExpiryDate.Value.Date < BusinessTime.Today);

            items[index] = item with
            {
                UnitPrice = old.UnitPrice,
                TaxPercent = old.TaxPercent,
                ProductBatchId = keepBatch ? old.ProductBatchId : item.ProductBatchId
            };
        }

        return kept;
    }

    public async Task<SaleInvoiceDto> UpdateSaleInvoiceAsync(int id, UpdateSaleInvoiceDto dto)
    {
        ValidateInvoiceDto(dto.BranchId, dto.WarehouseId, dto.Items);
        ValidateCreditSale(dto.IsCreditSale, dto.CustomerId);
        ValidateDiscountInput(dto.Items, dto.DiscountAmount);

        var stockEnabled = await _featurePermission.IsStockEnabledAsync();
        SaleInvoice? result = null;

        await _stockLedgerRepository.RunInSerializableTransactionAsync(async () =>
        {
            // A retry must not reuse rows changed by the failed attempt.
            _stockLedgerRepository.ClearTracking();

            var invoice = await _salesRepository.GetByIdAsync(id, dto.BusinessId, dto.BranchId)
                ?? throw new InvalidOperationException("Invoice not found.");
            await EnsureNoReturnsAsync(id, dto.BusinessId, dto.BranchId);

            if (invoice.Status != SaleInvoiceStatus.Completed)
                throw new InvalidOperationException(
                    $"Only completed invoices can be edited. Current status: {invoice.Status}.");

            await _accountingIntegration.ReverseTransactionAsync(
                id, GlTransactionType.Sale, $"Edit — {invoice.InvoiceNo}");

            // STEP 1: Reverse the existing stock ledger entries
            if (stockEnabled)
            {
                var originalEntries = await _stockLedgerRepository.GetByReferenceAsync(
                    id, dto.BusinessId, dto.BranchId, StockLedgerType.SaleEntry);

                var reversals = originalEntries.Select(e => new StockLedger
                {
                    ProductId          = e.ProductId,
                    VariantId          = e.VariantId,
                    WarehouseId        = e.WarehouseId,
                    Type               = StockLedgerType.SaleReversal,
                    ReferenceId        = id,
                    QuantityInBaseUnit = -e.QuantityInBaseUnit,
                    UnitId             = e.UnitId,
                    UnitQuantity       = e.UnitQuantity.HasValue ? -e.UnitQuantity.Value : null,
                    UnitPrice          = e.UnitPrice,
                    TotalAmount        = e.TotalAmount,
                    Date               = DateTime.UtcNow,
                    Remarks            = $"Correction Reversal — Invoice: {invoice.InvoiceNo}",
                    BusinessId         = dto.BusinessId,
                    BranchId           = dto.BranchId
                }).ToList();

                await _stockLedgerRepository.AddRangeAsync(reversals);
            }

            await _medicalBatchService.RestoreSaleBatchesAsync(invoice.Items.Where(i => !i.IsDeleted));

            var oldLines = invoice.Items.Where(i => !i.IsDeleted).OrderBy(i => i.Id).ToList();

            foreach (var item in invoice.Items)
                item.IsDeleted = true;

            var resolvedItems = await ResolveSaleItemsAsync(dto.Items, dto.PricingType, dto.BusinessId, dto.BranchId);
            var keptPriceLines = KeepSoldPrices(resolvedItems, oldLines, dto.PricingType == invoice.PricingType);
            var batchAllocation = await _medicalBatchService.AllocateForSaleAsync(
                dto.BusinessId,
                dto.BranchId,
                dto.WarehouseId,
                resolvedItems.Select((i, index) => new SaleBatchRequestLine
                {
                    KeepLinePrice = dto.PricingType == PricingType.Wholesale || keptPriceLines.Contains(index),
                    ProductId = i.ProductId,
                    VariantId = i.VariantId,
                    ProductName = i.ProductName,
                    UnitId = i.UnitId,
                    Quantity = i.Quantity,
                    ConversionFactor = i.ConversionFactor,
                    BaseQuantity = i.BaseQuantity,
                    UnitPrice = i.UnitPrice,
                    DiscountPercent = i.DiscountPercent,
                    DiscountAmount = i.DiscountAmount,
                    TaxPercent = i.TaxPercent,
                    ItemNote = i.ItemNote,
                    ProductBatchId = i.ProductBatchId
                }).ToList());

            var batchedItems = batchAllocation.Lines.Select(a => new ResolvedSaleLineItem(
                a.ProductId,
                a.ProductName,
                a.VariantId,
                a.UnitId,
                a.Quantity,
                a.ConversionFactor,
                a.BaseQuantity,
                a.UnitPrice,
                a.DiscountPercent,
                a.DiscountAmount,
                a.TaxPercent,
                a.ItemNote,
                a.ProductBatchId,
                a.BatchNo,
                a.ExpiryDate)).ToList();

            decimal subTotal = 0, totalDiscount = 0, totalTax = 0;

            var taxInclusive = (await GetTaxConfigAsync(dto.BranchId)).Inclusive;
            foreach (var i in batchedItems)
            {
                var lineDiscount = i.DiscountAmount > 0
                    ? i.DiscountAmount
                    : i.DiscountPercent > 0 ? i.UnitPrice * i.Quantity * i.DiscountPercent / 100 : 0;

                var grossLine = i.UnitPrice * i.Quantity;
                var netAfterDiscount = grossLine - lineDiscount;
                var (lineTax, lineTotal) = SaleTaxCalculator.ForLine(netAfterDiscount, i.TaxPercent, taxInclusive);

                subTotal       += grossLine;
                totalDiscount  += lineDiscount;
                totalTax       += lineTax;

                invoice.Items.Add(new SaleInvoiceItem
                {
                    ProductId        = i.ProductId,
                    VariantId        = i.VariantId,
                    UnitId           = i.UnitId,
                    Quantity         = i.Quantity,
                    ConversionFactor = i.ConversionFactor,
                    BaseQuantity     = i.BaseQuantity,
                    UnitPrice        = i.UnitPrice,
                    DiscountPercent  = i.DiscountPercent,
                    DiscountAmount   = lineDiscount,
                    TaxPercent       = i.TaxPercent,
                    TaxAmount        = lineTax,
                    LineTotal        = lineTotal,
                    ItemNote         = i.ItemNote,
                    ProductBatchId   = i.ProductBatchId,
                    BatchNo          = i.BatchNo,
                    ExpiryDate       = i.ExpiryDate,
                    BusinessId       = dto.BusinessId,
                    BranchId         = dto.BranchId
                });
            }

            totalDiscount += dto.DiscountAmount;

            invoice.CustomerId    = dto.CustomerId;
            invoice.WarehouseId   = dto.WarehouseId;
            invoice.PricingType   = dto.PricingType;
            invoice.PaymentMethod = dto.PaymentMethod;
            invoice.PaidAmount    = dto.PaidAmount;
            invoice.CashAmount    = dto.CashAmount;
            invoice.CardAmount    = dto.CardAmount;
            invoice.Notes         = dto.Notes;
            invoice.CashierName   = dto.CashierName;
            invoice.WaiterId      = dto.WaiterId is > 0 ? dto.WaiterId : null;
            invoice.WaiterName    = string.IsNullOrWhiteSpace(dto.WaiterName) ? null : dto.WaiterName.Trim();
            invoice.IsCreditSale  = dto.IsCreditSale;
            invoice.SubTotal      = subTotal;
            invoice.DiscountAmount = totalDiscount;
            invoice.TaxAmount     = totalTax;
            invoice.GrandTotal    = subTotal - totalDiscount + (taxInclusive ? 0m : totalTax);

            if (dto.IsCreditSale)
            {
                invoice.PaidAmount = 0;
                invoice.CashAmount = 0;
                invoice.CardAmount = 0;
                invoice.ReturnAmount = 0;
            }
            else
            {
                invoice.ReturnAmount = dto.PaidAmount > invoice.GrandTotal
                    ? dto.PaidAmount - invoice.GrandTotal : 0;
            }

            ValidateDiscountTotals(invoice.Items.Where(i => !i.IsDeleted), dto.DiscountAmount);
            await EnsurePaidInFullAsync(invoice, dto.PaidAmount);

            await _salesRepository.SaveChangesAsync();
            await _medicalBatchService.ConsumeAllocatedAsync(batchAllocation.Lines);

            if (stockEnabled)
            {
                await ValidateStockAvailabilityAsync(dto.BusinessId, dto.BranchId, dto.WarehouseId, dto.PricingType, dto.Items);

                await PostSaleStockOutAsync(invoice, dto.BusinessId, dto.BranchId, corrected: true);

                await _stockLedgerRepository.SaveChangesAsync();
            }

            result = await _salesRepository.GetByIdAsync(id, dto.BusinessId, dto.BranchId);
            await _accountingIntegration.PostSaleAsync(result!, stockEnabled);

            await _invoicePaymentService.RemovePosSalePaymentsAsync(id, dto.BusinessId, dto.BranchId);
            await _invoicePaymentService.RecordPosSalePaymentsAsync(result!);
        });

        if (stockEnabled)
        {
            await _lowStockAlertService.EvaluateAfterStockChangeAsync(
                dto.BusinessId,
                dto.BranchId,
                result!.Items
                    .Where(i => !i.IsDeleted)
                    .Select(i => new StockChangeItem(i.ProductId, i.VariantId, result.WarehouseId)));
        }

        return await MapInvoiceDtoAsync(result!);
    }

    public async Task<List<SaleLedgerEntryDto>> GetSaleLedgerHistoryAsync(
        int invoiceId, int businessId, int branchId)
    {
        var entries = await _stockLedgerRepository.GetByReferenceAsync(
            invoiceId, businessId, branchId,
            StockLedgerType.SaleEntry,
            StockLedgerType.SaleReversal);

        return entries
            .OrderBy(e => e.Date)
            .ThenBy(e => e.Id)
            .Select(e => new SaleLedgerEntryDto
            {
                Id               = e.Id,
                Type             = e.Type.ToString(),
                ProductId        = e.ProductId,
                ProductName      = e.Product?.ProductName ?? string.Empty,
                VariantId        = e.VariantId,
                VariantName      = e.Variant?.VariantName,
                WarehouseId      = e.WarehouseId,
                WarehouseName    = e.Warehouse?.Name ?? string.Empty,
                QuantityInBaseUnit = e.QuantityInBaseUnit,
                UnitPrice        = e.UnitPrice,
                TotalAmount      = e.TotalAmount,
                Date             = e.Date,
                Remarks          = e.Remarks
            }).ToList();
    }
}
