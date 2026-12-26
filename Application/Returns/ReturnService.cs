using POSSystem.Application.Accounting.Interfaces;
using POSSystem.Application.Auth.Interfaces;
using POSSystem.Application.Common.DTOs;
using POSSystem.Application.Common.Helpers;
using POSSystem.Application.Common.Interfaces;
using POSSystem.Application.Medical.Interfaces;
using POSSystem.Application.Payments.Interfaces;
using POSSystem.Application.Product.Interfaces;
using POSSystem.Application.ProductRecipes.Interfaces;
using POSSystem.Application.Purchase.Interfaces;
using POSSystem.Application.Sales.Interfaces;
using POSSystem.Application.Stock.DTOs;
using POSSystem.Application.Stock.Interfaces;
using POSSystem.Domain;

namespace POSSystem.Application.Returns;

public class ReturnService : IReturnService
{
    private readonly IReturnRepository _returns;
    private readonly ISalesRepository _sales;
    private readonly IPurchaseRepository _purchases;
    private readonly IProductRepository _products;
    private readonly IStockLedgerRepository _stock;
    private readonly IStockValidationService _stockValidation;
    private readonly IInvoicePaymentService _payments;
    private readonly IAccountingIntegrationService _accounting;
    private readonly IMedicalBatchService _batches;
    private readonly IProductRecipeRuntimeService _recipes;
    private readonly IFeaturePermissionService _features;
    private readonly ILowStockAlertService _lowStock;

    public ReturnService(
        IReturnRepository returns,
        ISalesRepository sales,
        IPurchaseRepository purchases,
        IProductRepository products,
        IStockLedgerRepository stock,
        IStockValidationService stockValidation,
        IInvoicePaymentService payments,
        IAccountingIntegrationService accounting,
        IMedicalBatchService batches,
        IProductRecipeRuntimeService recipes,
        IFeaturePermissionService features,
        ILowStockAlertService lowStock)
    {
        _returns = returns;
        _sales = sales;
        _purchases = purchases;
        _products = products;
        _stock = stock;
        _stockValidation = stockValidation;
        _payments = payments;
        _accounting = accounting;
        _batches = batches;
        _recipes = recipes;
        _features = features;
        _lowStock = lowStock;
    }

    /// <summary>An invoice line, sale or purchase, seen the same way.</summary>
    private sealed record Line(
        int Id, int ProductId, int? VariantId, int UnitId, decimal Quantity, decimal BaseQuantity,
        decimal Worth, decimal UnitPrice, string? BatchNo);

    private sealed record Source(
        int Id, string InvoiceNo, DateTime Date, int? CustomerId, int? SupplierId, string PartyName,
        int WarehouseId, decimal Total, decimal BalanceDue, List<Line> Lines);

    public async Task<PagedResultDto<ReturnNoteDto>> GetPagedAsync(
        ReturnType type, int businessId, int branchId, ReturnListQueryDto query)
    {
        var (page, pageSize) = query.Normalize();
        var (rows, total) = await _returns.GetPagedAsync(type, businessId, branchId, query);
        return new PagedResultDto<ReturnNoteDto>
        {
            Data = await MapAsync(rows),
            TotalRecords = total,
            TotalPages = (int)Math.Ceiling(total / (double)pageSize),
            CurrentPage = page
        };
    }

    public async Task<ReturnNoteDto?> GetByIdAsync(ReturnType type, int id, int businessId, int branchId)
    {
        var note = await _returns.GetByIdAsync(type, id, businessId, branchId);
        return note == null ? null : (await MapAsync(new[] { note }))[0];
    }

    public Task<List<ReturnSourceOptionDto>> SearchSourcesAsync(
        ReturnType type, int businessId, int branchId, string? search) =>
        _returns.SearchSourcesAsync(type, businessId, branchId, search);

    public async Task<ReturnSourceDto> GetSourceAsync(ReturnType type, int sourceId, int businessId, int branchId)
    {
        var source = await LoadSourceAsync(type, sourceId, businessId, branchId);
        var previous = await _returns.GetForSourceAsync(type, sourceId, businessId, branchId);
        var returned = ReturnedQuantities(previous);
        var (products, units) = await _returns.GetNamesAsync(
            source.Lines.Select(l => l.ProductId).Distinct().ToList(),
            source.Lines.Select(l => l.UnitId).Distinct().ToList());

        return new ReturnSourceDto
        {
            Id = source.Id,
            InvoiceNo = source.InvoiceNo,
            Date = source.Date,
            PartyName = source.PartyName,
            Total = source.Total,
            BalanceDue = source.BalanceDue,
            ReturnedTotal = previous.Sum(r => r.TotalAmount),
            Lines = source.Lines.Select(l => new ReturnSourceLineDto
            {
                SourceItemId = l.Id,
                ProductName = products.GetValueOrDefault(l.ProductId, string.Empty),
                UnitName = units.GetValueOrDefault(l.UnitId, string.Empty),
                BatchNo = l.BatchNo,
                Quantity = l.Quantity,
                ReturnedQuantity = returned.GetValueOrDefault(l.Id),
                ReturnableQuantity = l.Quantity - returned.GetValueOrDefault(l.Id),
                UnitAmount = l.Quantity > 0 ? Math.Round(l.Worth / l.Quantity, 4) : 0
            }).ToList()
        };
    }

    public async Task<ReturnNoteDto> CreateAsync(ReturnType type, CreateReturnDto dto)
    {
        if (dto.BranchId <= 0) throw new InvalidOperationException("BranchId is required.");
        var wanted = (dto.Items ?? new()).Where(i => i.Quantity != 0).ToList();
        if (wanted.Count == 0)
            throw new InvalidOperationException("Enter the quantity to return for at least one item.");
        if (wanted.Any(i => i.Quantity < 0))
            throw new InvalidOperationException("Return quantity cannot be negative.");
        if (wanted.GroupBy(i => i.SourceItemId).Any(g => g.Count() > 1))
            throw new InvalidOperationException("The same item is listed twice.");

        var stockEnabled = await _features.IsStockEnabledAsync();
        ReturnNote note = null!;
        var stockChanges = new List<StockChangeItem>();

        await _stock.RunInSerializableTransactionAsync(async () =>
        {
            // A retry must not reuse rows changed by the failed attempt.
            _stock.ClearTracking();
            stockChanges.Clear();

            var source = await LoadSourceAsync(type, dto.SourceId, dto.BusinessId, dto.BranchId);
            var previous = await _returns.GetForSourceAsync(type, dto.SourceId, dto.BusinessId, dto.BranchId);
            note = await BuildNoteAsync(type, dto, source, previous);

            await _returns.AddAsync(note);
            await _returns.SaveChangesAsync();

            var restocked = new List<SaleInvoiceItem>();
            if (stockEnabled && note.Restocked)
                await MoveStockAsync(note, source, stockChanges, restocked);

            await _accounting.PostReturnAsync(note, stockEnabled, restocked);

            if (note.CreditAmount > 0)
                await _payments.RecordReturnCreditAsync(note);
        });

        if (stockEnabled && stockChanges.Count > 0)
            await _lowStock.EvaluateAfterStockChangeAsync(dto.BusinessId, dto.BranchId, stockChanges);

        return (await MapAsync(new[] { (await _returns.GetByIdAsync(type, note.Id, dto.BusinessId, dto.BranchId))! }))[0];
    }

    private async Task<ReturnNote> BuildNoteAsync(
        ReturnType type, CreateReturnDto dto, Source source, List<ReturnNote> previous)
    {
        var returned = ReturnedQuantities(previous);
        var (products, units) = await _returns.GetNamesAsync(
            source.Lines.Select(l => l.ProductId).Distinct().ToList(),
            source.Lines.Select(l => l.UnitId).Distinct().ToList());

        var note = new ReturnNote
        {
            Type = type,
            ReturnNo = $"{(type == ReturnType.Sale ? "SR" : "PR")}-{source.InvoiceNo}-{previous.Count + 1}",
            SourceId = source.Id,
            SourceNo = source.InvoiceNo,
            CustomerId = source.CustomerId,
            SupplierId = source.SupplierId,
            PartyName = source.PartyName,
            WarehouseId = source.WarehouseId,
            ReturnDate = DateTime.UtcNow,
            RefundMethod = dto.RefundMethod,
            Restocked = type == ReturnType.Purchase || dto.Restock,
            Reason = string.IsNullOrWhiteSpace(dto.Reason) ? null : dto.Reason.Trim(),
            CreatedByName = dto.CreatedByName,
            BusinessId = dto.BusinessId,
            BranchId = dto.BranchId
        };

        foreach (var request in dto.Items.Where(i => i.Quantity > 0))
        {
            var line = source.Lines.FirstOrDefault(l => l.Id == request.SourceItemId)
                ?? throw new InvalidOperationException("One of the items is not on this invoice.");
            var left = line.Quantity - returned.GetValueOrDefault(line.Id);
            var name = products.GetValueOrDefault(line.ProductId, "item");
            if (request.Quantity > left)
                throw new InvalidOperationException($"Only {left:0.####} of '{name}' can still be returned.");

            var share = request.Quantity / line.Quantity;
            note.Items.Add(new ReturnNoteItem
            {
                SourceItemId = line.Id,
                ProductId = line.ProductId,
                VariantId = line.VariantId,
                UnitId = line.UnitId,
                ProductName = name,
                UnitName = units.GetValueOrDefault(line.UnitId, string.Empty),
                Quantity = request.Quantity,
                BaseQuantity = Math.Round(line.BaseQuantity * share, 4),
                Amount = Math.Round(line.Worth * share, 2, MidpointRounding.AwayFromZero),
                BatchNo = line.BatchNo,
                BusinessId = dto.BusinessId,
                BranchId = dto.BranchId
            });
        }

        // Rounding must never give back more (or, once everything is back, less) than was charged.
        var remaining = source.Total - previous.Sum(r => r.TotalAmount);
        var everythingBack = source.Lines.All(l =>
            returned.GetValueOrDefault(l.Id) + note.Items.Where(i => i.SourceItemId == l.Id).Sum(i => i.Quantity) >= l.Quantity);
        var total = note.Items.Sum(i => i.Amount);
        note.TotalAmount = everythingBack ? remaining : Math.Min(total, remaining);
        note.Items.Last().Amount += note.TotalAmount - total;

        note.CreditAmount = Math.Clamp(source.BalanceDue, 0, note.TotalAmount);
        note.RefundAmount = note.TotalAmount - note.CreditAmount;
        return note;
    }

    private async Task MoveStockAsync(
        ReturnNote note, Source source, List<StockChangeItem> changes, List<SaleInvoiceItem> restocked)
    {
        var isSale = note.Type == ReturnType.Sale;
        var entries = new List<StockLedger>();

        StockLedger Entry(int productId, int? variantId, decimal baseQuantity, ReturnNoteItem item, Line line) => new()
        {
            ProductId = productId,
            VariantId = variantId,
            WarehouseId = note.WarehouseId,
            Type = isSale ? StockLedgerType.SaleReturn : StockLedgerType.PurchaseReturn,
            ReferenceId = note.Id,
            QuantityInBaseUnit = isSale ? baseQuantity : -baseQuantity,
            UnitId = productId == item.ProductId ? item.UnitId : null,
            UnitQuantity = productId == item.ProductId ? (isSale ? item.Quantity : -item.Quantity) : null,
            UnitPrice = line.UnitPrice,
            TotalAmount = item.Amount,
            Date = note.ReturnDate,
            Remarks = $"{(isSale ? "Sale" : "Purchase")} Return {note.ReturnNo}",
            BusinessId = note.BusinessId,
            BranchId = note.BranchId
        };

        var requirements = new List<StockRequirement>();
        foreach (var item in note.Items)
        {
            var line = source.Lines.First(l => l.Id == item.SourceItemId);
            if (isSale)
            {
                restocked.Add(new SaleInvoiceItem { ProductId = item.ProductId, BaseQuantity = item.BaseQuantity });
                var recipe = await _recipes.ResolveForSaleAsync(
                    item.ProductId, item.BaseQuantity, note.BusinessId, note.BranchId);
                if (recipe.UseRecipeDeduction)
                {
                    entries.AddRange(recipe.IngredientLines.Select(r =>
                        Entry(r.ProductId, r.VariantId, r.BaseQuantity, item, line)));
                    continue;
                }

                var product = await _products.GetByIdAsync(item.ProductId, note.BusinessId, note.BranchId);
                var keepsStock = product?.TrackStock
                    ?? !(product?.ProductTypeDefinition?.IsService == true
                         || product?.ProductTypeDefinition?.IsStockItem == false);
                if (!keepsStock)
                    continue;
            }
            else
            {
                requirements.Add(new StockRequirement
                {
                    ProductId = item.ProductId,
                    VariantId = item.VariantId,
                    BaseQuantity = item.BaseQuantity,
                    ProductName = item.ProductName,
                    BaseUnitName = "base units"
                });
            }

            entries.Add(Entry(item.ProductId, item.VariantId, item.BaseQuantity, item, line));
        }

        // Goods already sold cannot be sent back to the supplier.
        if (requirements.Count > 0)
            await _stockValidation.ValidateAvailabilityAsync(
                note.BusinessId, note.BranchId, note.WarehouseId, requirements);

        await _stock.AddRangeAsync(entries);
        await _stock.SaveChangesAsync();
        changes.AddRange(entries.Select(e => new StockChangeItem(e.ProductId, e.VariantId, e.WarehouseId)));

        await _batches.AdjustStockAsync(
            note.BusinessId, note.BranchId, note.WarehouseId,
            note.Items
                .Where(i => !string.IsNullOrWhiteSpace(i.BatchNo))
                .Select(i => (i.BatchNo!.Trim(), i.ProductId, i.VariantId, isSale ? i.BaseQuantity : -i.BaseQuantity))
                .ToList());
    }

    private async Task<Source> LoadSourceAsync(ReturnType type, int sourceId, int businessId, int branchId)
    {
        if (type == ReturnType.Sale)
        {
            var invoice = await _sales.GetByIdAsync(sourceId, businessId, branchId)
                ?? throw new InvalidOperationException("Invoice not found.");
            if (invoice.Status != SaleInvoiceStatus.Completed)
                throw new InvalidOperationException("Only completed invoices can be returned.");

            var items = invoice.Items.Where(i => !i.IsDeleted).OrderBy(i => i.Id).ToList();
            // A bill discount is spread over the lines in proportion to their value.
            var linesTotal = items.Sum(i => i.LineTotal);
            var factor = linesTotal > 0 ? invoice.GrandTotal / linesTotal : 0;

            var paid = await _payments.GetTotalPaidForSaleInvoiceAsync(invoice.Id, businessId, branchId);
            if (!invoice.IsCreditSale)
                paid = Math.Max(paid, invoice.PaidAmount);

            return new Source(
                invoice.Id, invoice.InvoiceNo, invoice.SaleDate, invoice.CustomerId, null,
                invoice.Customer?.Name ?? "Walk-In", invoice.WarehouseId, invoice.GrandTotal,
                Math.Max(0, invoice.GrandTotal - paid),
                items.Select(i => new Line(
                    i.Id, i.ProductId, i.VariantId, i.UnitId, i.Quantity, i.BaseQuantity,
                    i.LineTotal * factor, i.UnitPrice, i.BatchNo)).ToList());
        }

        var purchase = await _purchases.GetByIdWithItemsAsync(sourceId, businessId, branchId)
            ?? throw new InvalidOperationException("Purchase not found.");
        if (purchase.Status != PurchaseStatus.Posted)
            throw new InvalidOperationException("Only posted purchases can be returned.");

        var balance = 0m;
        if (purchase.IsCreditPurchase)
            balance = Math.Max(0, purchase.TotalAmount
                - await _payments.GetTotalPaidForPurchaseAsync(purchase.Id, businessId, branchId));

        return new Source(
            purchase.Id, purchase.InvoiceNo, purchase.PurchaseDate, null, purchase.SupplierId,
            purchase.Supplier?.Name ?? string.Empty, purchase.WarehouseId, purchase.TotalAmount, balance,
            purchase.Items.Where(i => !i.IsDeleted).OrderBy(i => i.Id).Select(i => new Line(
                i.Id, i.ProductId, i.VariantId, i.UnitId, i.Quantity,
                i.BaseQuantity > 0 ? i.BaseQuantity : i.Quantity,
                i.TotalCost, i.CostPrice, i.BatchNo)).ToList());
    }

    private static Dictionary<int, decimal> ReturnedQuantities(IEnumerable<ReturnNote> notes) =>
        notes.SelectMany(n => n.Items)
            .GroupBy(i => i.SourceItemId)
            .ToDictionary(g => g.Key, g => g.Sum(i => i.Quantity));

    private async Task<List<ReturnNoteDto>> MapAsync(IReadOnlyCollection<ReturnNote> notes)
    {
        var baseUnits = await _returns.GetBaseUnitNamesAsync(
            notes.SelectMany(n => n.Items).Select(i => i.ProductId).Distinct().ToList());
        return notes.Select(n => Map(n, baseUnits)).ToList();
    }

    private static ReturnNoteDto Map(ReturnNote n, IReadOnlyDictionary<int, string> baseUnits) => new()
    {
        Id = n.Id,
        ReturnNo = n.ReturnNo,
        SourceNo = n.SourceNo,
        PartyName = n.PartyName,
        ReturnDate = n.ReturnDate,
        TotalAmount = n.TotalAmount,
        CreditAmount = n.CreditAmount,
        RefundAmount = n.RefundAmount,
        RefundMethod = n.RefundMethod.ToString(),
        Restocked = n.Restocked,
        Reason = n.Reason,
        CreatedByName = n.CreatedByName,
        Items = n.Items.OrderBy(i => i.Id).Select(i => new ReturnNoteLineDto
        {
            ProductName = i.ProductName,
            UnitName = i.UnitName,
            BatchNo = i.BatchNo,
            Quantity = i.Quantity,
            BaseQuantity = i.BaseQuantity,
            BaseUnitName = baseUnits.GetValueOrDefault(i.ProductId, string.Empty),
            Amount = i.Amount
        }).ToList()
    };
}
