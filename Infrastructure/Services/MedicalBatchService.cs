using Microsoft.EntityFrameworkCore;
using POSSystem.Application.Common.Constants;
using POSSystem.Application.Medical.DTOs;
using POSSystem.Application.Medical.Interfaces;
using POSSystem.Application.ModuleSettings.Interfaces;
using POSSystem.Domain;
using POSSystem.Infrastructure.Data;

namespace POSSystem.Infrastructure.Services;

public class MedicalBatchService : IMedicalBatchService
{
    public const int NearExpiryWarningDays = 30;

    private readonly POSDbContext _context;
    private readonly IModuleSettingService _moduleSettings;

    public MedicalBatchService(POSDbContext context, IModuleSettingService moduleSettings)
    {
        _context = context;
        _moduleSettings = moduleSettings;
    }

    public async Task<bool> IsBatchTrackingEnabledAsync(int? branchId)
    {
        var medicalOn = await _moduleSettings.GetBool(
            ModuleSettingKeys.Medical,
            ModuleSettingKeys.MedicalSettings.IsMedicalEnabled,
            branchId);
        if (!medicalOn) return false;

        return await _moduleSettings.GetBool(
            ModuleSettingKeys.Medical,
            ModuleSettingKeys.MedicalSettings.EnableBatchTracking,
            branchId);
    }

    private async Task<bool> IsExpiryTrackingEnabledAsync(int? branchId) =>
        await _moduleSettings.GetBool(
            ModuleSettingKeys.Medical,
            ModuleSettingKeys.MedicalSettings.EnableExpiryTracking,
            branchId);

    public async Task UpsertStockAsync(
        int businessId,
        int branchId,
        int warehouseId,
        IReadOnlyList<PurchaseBatchIntakeLine> lines)
    {
        if (!await IsBatchTrackingEnabledAsync(branchId))
            return;

        var productIds = lines.Select(l => l.ProductId).Distinct().ToList();
        var batchProducts = await _context.Products.AsNoTracking()
            .Where(p => productIds.Contains(p.Id) && p.HasBatch)
            .Select(p => p.Id)
            .ToListAsync();
        var batchProductSet = batchProducts.ToHashSet();

        foreach (var line in lines)
        {
            if (!batchProductSet.Contains(line.ProductId))
                continue;

            if (string.IsNullOrWhiteSpace(line.BatchNo) || line.QtyInBase <= 0)
                continue;

            var batchNo = line.BatchNo.Trim();
            var existing = await FindBatchAsync(
                businessId, branchId, warehouseId, line.ProductId, line.VariantId, batchNo);

            if (existing == null)
            {
                _context.ProductBatches.Add(new ProductBatch
                {
                    ProductId = line.ProductId,
                    VariantId = line.VariantId,
                    WarehouseId = warehouseId,
                    BatchNo = batchNo,
                    ExpiryDate = line.ExpiryDate,
                    PurchaseRate = line.PurchaseRate,
                    SaleRate = line.SaleRate,
                    Qty = line.QtyInBase,
                    BusinessId = businessId,
                    BranchId = branchId,
                    CreatedAt = DateTime.UtcNow
                });
            }
            else
            {
                existing.Qty += line.QtyInBase;
                if (line.ExpiryDate.HasValue)
                    existing.ExpiryDate = line.ExpiryDate;
                if (line.PurchaseRate > 0)
                    existing.PurchaseRate = line.PurchaseRate;
                if (line.SaleRate > 0)
                    existing.SaleRate = line.SaleRate;
                existing.UpdatedAt = DateTime.UtcNow;
            }
        }

        await _context.SaveChangesAsync();
    }

    public async Task AdjustStockAsync(
        int businessId,
        int branchId,
        int warehouseId,
        IReadOnlyList<(string BatchNo, int ProductId, int? VariantId, decimal QtyDeltaInBase)> adjustments)
    {
        if (!await IsBatchTrackingEnabledAsync(branchId))
            return;

        foreach (var adj in adjustments)
        {
            if (string.IsNullOrWhiteSpace(adj.BatchNo) || adj.QtyDeltaInBase == 0)
                continue;

            var existing = await FindBatchAsync(
                businessId, branchId, warehouseId, adj.ProductId, adj.VariantId, adj.BatchNo.Trim());

            if (existing == null)
            {
                if (adj.QtyDeltaInBase < 0)
                    continue;

                _context.ProductBatches.Add(new ProductBatch
                {
                    ProductId = adj.ProductId,
                    VariantId = adj.VariantId,
                    WarehouseId = warehouseId,
                    BatchNo = adj.BatchNo.Trim(),
                    Qty = adj.QtyDeltaInBase,
                    BusinessId = businessId,
                    BranchId = branchId,
                    CreatedAt = DateTime.UtcNow
                });
            }
            else
            {
                existing.Qty += adj.QtyDeltaInBase;
                if (existing.Qty < 0)
                    existing.Qty = 0;
                existing.UpdatedAt = DateTime.UtcNow;
            }
        }

        await _context.SaveChangesAsync();
    }

    public async Task MoveBatchStockAsync(
        int businessId,
        int branchId,
        int fromWarehouseId,
        int toWarehouseId,
        IReadOnlyList<(string BatchNo, int ProductId, int? VariantId, decimal QtyInBase)> moves)
    {
        if (!await IsBatchTrackingEnabledAsync(branchId))
            return;

        foreach (var m in moves)
        {
            if (string.IsNullOrWhiteSpace(m.BatchNo) || m.QtyInBase <= 0)
                continue;

            var source = await FindBatchAsync(
                businessId, branchId, fromWarehouseId, m.ProductId, m.VariantId, m.BatchNo.Trim())
                ?? throw new InvalidOperationException($"Batch '{m.BatchNo}' was not found in the source warehouse.");

            if (source.Qty < m.QtyInBase)
                throw new InvalidOperationException(
                    $"Batch '{source.BatchNo}' has only {source.Qty:0.####} in the source warehouse (needed {m.QtyInBase:0.####}).");

            source.Qty -= m.QtyInBase;
            source.UpdatedAt = DateTime.UtcNow;

            var target = await FindBatchAsync(
                businessId, branchId, toWarehouseId, m.ProductId, m.VariantId, source.BatchNo);
            if (target == null)
            {
                _context.ProductBatches.Add(new ProductBatch
                {
                    ProductId = source.ProductId,
                    VariantId = source.VariantId,
                    WarehouseId = toWarehouseId,
                    BatchNo = source.BatchNo,
                    ExpiryDate = source.ExpiryDate,
                    PurchaseRate = source.PurchaseRate,
                    SaleRate = source.SaleRate,
                    Qty = m.QtyInBase,
                    BusinessId = businessId,
                    BranchId = branchId,
                    CreatedAt = DateTime.UtcNow
                });
            }
            else
            {
                target.Qty += m.QtyInBase;
                target.UpdatedAt = DateTime.UtcNow;
            }
        }

        await _context.SaveChangesAsync();
    }

    public async Task RestoreSaleBatchesAsync(IEnumerable<SaleInvoiceItem> items)
    {
        var list = items.Where(i => !i.IsDeleted && i.ProductBatchId.HasValue && i.BaseQuantity > 0).ToList();
        if (list.Count == 0)
            return;

        foreach (var item in list)
        {
            var batch = await _context.ProductBatches.FirstOrDefaultAsync(b => b.Id == item.ProductBatchId!.Value);
            if (batch == null)
                continue;

            batch.Qty += item.BaseQuantity;
            batch.UpdatedAt = DateTime.UtcNow;
        }

        await _context.SaveChangesAsync();
    }

    public async Task<IReadOnlyList<ProductBatchDto>> ListAvailableAsync(
        int businessId,
        int branchId,
        int productId,
        int? variantId = null,
        int? warehouseId = null,
        bool includeExpired = false)
    {
        if (!await IsBatchTrackingEnabledAsync(branchId))
            return Array.Empty<ProductBatchDto>();

        var today = DateTime.UtcNow.Date;
        var near = today.AddDays(NearExpiryWarningDays);
        var expiryOn = await IsExpiryTrackingEnabledAsync(branchId);

        var query = _context.ProductBatches.AsNoTracking()
            .Where(b =>
                b.BusinessId == businessId &&
                b.BranchId == branchId &&
                b.ProductId == productId &&
                b.Qty > 0);

        if (variantId.HasValue)
            query = query.Where(b => b.VariantId == variantId);
        if (warehouseId.HasValue && warehouseId.Value > 0)
            query = query.Where(b => b.WarehouseId == warehouseId.Value);

        var rows = await query
            .OrderBy(b => b.ExpiryDate ?? DateTime.MaxValue)
            .ThenBy(b => b.BatchNo)
            .ToListAsync();

        return rows
            .Select(b => MapDto(b, today, near, expiryOn))
            .Where(b => includeExpired || !b.IsExpired)
            .ToList();
    }

    public async Task<MedicalBatchInfoDto?> GetFifoBatchAsync(
        int businessId, int branchId, int productId, int? variantId = null, int? warehouseId = null)
    {
        var batches = await ListAvailableAsync(businessId, branchId, productId, variantId, warehouseId);
        var first = batches.FirstOrDefault();
        if (first == null)
            return null;

        return new MedicalBatchInfoDto
        {
            ProductBatchId = first.Id,
            BatchNo = first.BatchNo,
            ExpiryDate = first.ExpiryDate,
            MRP = first.SaleRate > 0 ? first.SaleRate : null,
            Qty = first.Qty,
            Source = "ProductBatches",
            IsNearExpiry = first.IsNearExpiry,
            Warning = first.Warning
        };
    }

    public async Task<SaleBatchAllocationResult> AllocateForSaleAsync(
        int businessId,
        int branchId,
        int warehouseId,
        IReadOnlyList<SaleBatchRequestLine> lines)
    {
        var result = new SaleBatchAllocationResult();

        if (!await IsBatchTrackingEnabledAsync(branchId))
        {
            foreach (var line in lines)
                result.Lines.Add(CopyWithoutBatch(line));
            return result;
        }

        var productIds = lines.Select(l => l.ProductId).Distinct().ToList();
        var productFlags = await _context.Products.AsNoTracking()
            .Where(p => productIds.Contains(p.Id))
            .Select(p => new { p.Id, p.HasBatch, p.HasExpiry })
            .ToDictionaryAsync(p => p.Id);

        var expiryModuleOn = await IsExpiryTrackingEnabledAsync(branchId);
        var today = DateTime.UtcNow.Date;
        var near = today.AddDays(NearExpiryWarningDays);

        // Working copy of remaining qty so multi-line sales don't double-allocate
        var stock = await _context.ProductBatches
            .Where(b =>
                b.BusinessId == businessId &&
                b.BranchId == branchId &&
                b.WarehouseId == warehouseId &&
                b.Qty > 0)
            .ToListAsync();

        var remaining = stock.ToDictionary(b => b.Id, b => b.Qty);

        foreach (var line in lines)
        {
            if (line.BaseQuantity <= 0)
                continue;

            productFlags.TryGetValue(line.ProductId, out var flags);
            var useBatch = flags?.HasBatch == true;
            var expiryOn = expiryModuleOn && flags?.HasExpiry == true;

            if (!useBatch)
            {
                result.Lines.Add(CopyWithoutBatch(line));
                continue;
            }

            if (line.ProductBatchId.HasValue)
            {
                var batch = stock.FirstOrDefault(b =>
                    b.Id == line.ProductBatchId.Value &&
                    b.ProductId == line.ProductId &&
                    (line.VariantId == null || b.VariantId == line.VariantId))
                    ?? throw new InvalidOperationException(
                        $"Batch not found for '{line.ProductName}'.");

                var avail = remaining.GetValueOrDefault(batch.Id);
                if (avail < line.BaseQuantity)
                    throw new InvalidOperationException(
                        $"Insufficient batch stock for '{line.ProductName}' batch '{batch.BatchNo}'. Available: {avail}, needed: {line.BaseQuantity}.");

                if (expiryOn && batch.ExpiryDate.HasValue && batch.ExpiryDate.Value.Date < today)
                    throw new InvalidOperationException(
                        $"Cannot sell '{line.ProductName}': batch '{batch.BatchNo}' expired on {batch.ExpiryDate:yyyy-MM-dd}.");

                remaining[batch.Id] = avail - line.BaseQuantity;
                var useBatchRate = flags?.HasBatch == true && flags?.HasExpiry == true;
                var allocated = CopyWithBatch(line, batch, today, near, expiryOn, useBatchRate);
                result.Lines.Add(allocated);
                if (!string.IsNullOrEmpty(allocated.NearExpiryWarning))
                    result.Warnings.Add(allocated.NearExpiryWarning);
                continue;
            }

            // FIFO auto-pick — may split across batches
            var candidates = stock
                .Where(b =>
                    b.ProductId == line.ProductId &&
                    (line.VariantId == null ? b.VariantId == null : b.VariantId == line.VariantId) &&
                    remaining.GetValueOrDefault(b.Id) > 0)
                .Where(b => !(expiryOn && b.ExpiryDate.HasValue && b.ExpiryDate.Value.Date < today))
                .OrderBy(b => b.ExpiryDate ?? DateTime.MaxValue)
                .ThenBy(b => b.BatchNo)
                .ToList();

            var need = line.BaseQuantity;
            var totalAvail = candidates.Sum(b => remaining.GetValueOrDefault(b.Id));
            if (totalAvail < need)
                throw new InvalidOperationException(
                    $"Insufficient batch stock for '{line.ProductName}'. Available: {totalAvail}, needed: {need}.");

            var factor = line.ConversionFactor <= 0 ? 1m : line.ConversionFactor;
            var portions = new List<(ProductBatch Batch, decimal BaseQty)>();

            foreach (var batch in candidates)
            {
                if (need <= 0) break;
                var take = Math.Min(remaining[batch.Id], need);
                if (take <= 0) continue;
                portions.Add((batch, take));
                remaining[batch.Id] -= take;
                need -= take;
            }

            var discountLeft = line.DiscountAmount;
            for (var i = 0; i < portions.Count; i++)
            {
                var (batch, baseQty) = portions[i];
                var isLast = i == portions.Count - 1;
                var qty = Math.Round(baseQty / factor, 4, MidpointRounding.AwayFromZero); // unit quantity = base quantity / factor
                var share = line.BaseQuantity <= 0 ? 0 : baseQty / line.BaseQuantity;
                var discount = isLast
                    ? discountLeft
                    : Math.Round(line.DiscountAmount * share, 2, MidpointRounding.AwayFromZero);
                discountLeft -= discount;

                var part = new SaleBatchRequestLine
                {
                    KeepLinePrice = line.KeepLinePrice,
                    ProductId = line.ProductId,
                    VariantId = line.VariantId,
                    ProductName = line.ProductName,
                    UnitId = line.UnitId,
                    Quantity = qty,
                    ConversionFactor = line.ConversionFactor,
                    BaseQuantity = baseQty,
                    UnitPrice = line.UnitPrice,
                    DiscountPercent = line.DiscountPercent,
                    DiscountAmount = discount,
                    TaxPercent = line.TaxPercent,
                    ItemNote = line.ItemNote,
                    ProductBatchId = batch.Id
                };

                var useBatchRate = flags?.HasBatch == true && flags?.HasExpiry == true;
                var allocated = CopyWithBatch(part, batch, today, near, expiryOn, useBatchRate);
                result.Lines.Add(allocated);
                if (!string.IsNullOrEmpty(allocated.NearExpiryWarning))
                    result.Warnings.Add(allocated.NearExpiryWarning);
            }
        }

        return result;
    }

    public async Task ConsumeAllocatedAsync(IReadOnlyList<SaleBatchAllocatedLine> lines)
    {
        foreach (var line in lines.Where(l => l.ProductBatchId.HasValue && l.BaseQuantity > 0))
        {
            var batch = await _context.ProductBatches.FirstOrDefaultAsync(b => b.Id == line.ProductBatchId!.Value)
                ?? throw new InvalidOperationException($"Batch #{line.ProductBatchId} not found during stock consume.");

            if (batch.Qty < line.BaseQuantity)
                throw new InvalidOperationException(
                    $"Insufficient batch stock for '{line.ProductName}' batch '{batch.BatchNo}'.");

            batch.Qty -= line.BaseQuantity;
            batch.UpdatedAt = DateTime.UtcNow;
        }

        await _context.SaveChangesAsync();
    }

    private async Task<ProductBatch?> FindBatchAsync(
        int businessId, int branchId, int warehouseId, int productId, int? variantId, string batchNo)
    {
        return await _context.ProductBatches.FirstOrDefaultAsync(b =>
            b.BusinessId == businessId &&
            b.BranchId == branchId &&
            b.WarehouseId == warehouseId &&
            b.ProductId == productId &&
            b.VariantId == variantId &&
            b.BatchNo == batchNo);
    }

    private static ProductBatchDto MapDto(ProductBatch b, DateTime today, DateTime near, bool expiryOn)
    {
        var expired = expiryOn && b.ExpiryDate.HasValue && b.ExpiryDate.Value.Date < today;
        var nearExpiry = !expired && expiryOn && b.ExpiryDate.HasValue && b.ExpiryDate.Value.Date <= near;
        string? warning = null;
        if (expired)
            warning = $"Expired on {b.ExpiryDate:yyyy-MM-dd}";
        else if (nearExpiry)
            warning = $"Near expiry ({b.ExpiryDate:yyyy-MM-dd})";

        return new ProductBatchDto
        {
            Id = b.Id,
            ProductId = b.ProductId,
            VariantId = b.VariantId,
            WarehouseId = b.WarehouseId,
            BatchNo = b.BatchNo,
            ExpiryDate = b.ExpiryDate,
            PurchaseRate = b.PurchaseRate,
            SaleRate = b.SaleRate,
            Qty = b.Qty,
            IsExpired = expired,
            IsNearExpiry = nearExpiry,
            Warning = warning
        };
    }

    private static SaleBatchAllocatedLine CopyWithoutBatch(SaleBatchRequestLine line) => new()
    {
        ProductId = line.ProductId,
        VariantId = line.VariantId,
        ProductName = line.ProductName,
        UnitId = line.UnitId,
        Quantity = line.Quantity,
        ConversionFactor = line.ConversionFactor,
        BaseQuantity = line.BaseQuantity,
        UnitPrice = line.UnitPrice,
        DiscountPercent = line.DiscountPercent,
        DiscountAmount = line.DiscountAmount,
        TaxPercent = line.TaxPercent,
        ItemNote = line.ItemNote
    };

    private static SaleBatchAllocatedLine CopyWithBatch(
        SaleBatchRequestLine line,
        ProductBatch batch,
        DateTime today,
        DateTime near,
        bool expiryOn,
        bool useBatchRate)
    {
        var nearExpiry = expiryOn && batch.ExpiryDate.HasValue
            && batch.ExpiryDate.Value.Date >= today
            && batch.ExpiryDate.Value.Date <= near;

        // Medical batch-rate pricing: SaleRate is per base unit → scale by selling-unit factor.
        var unitPrice = line.UnitPrice;
        if (useBatchRate && !line.KeepLinePrice && batch.SaleRate > 0)
        {
            var factor = line.ConversionFactor > 0 ? line.ConversionFactor : 1m;
            unitPrice = batch.SaleRate * factor;
        }

        return new SaleBatchAllocatedLine
        {
            ProductId = line.ProductId,
            VariantId = line.VariantId,
            ProductName = line.ProductName,
            UnitId = line.UnitId,
            Quantity = line.Quantity,
            ConversionFactor = line.ConversionFactor,
            BaseQuantity = line.BaseQuantity,
            UnitPrice = unitPrice,
            DiscountPercent = line.DiscountPercent,
            DiscountAmount = line.DiscountAmount,
            TaxPercent = line.TaxPercent,
            ItemNote = line.ItemNote,
            ProductBatchId = batch.Id,
            BatchNo = batch.BatchNo,
            ExpiryDate = batch.ExpiryDate,
            NearExpiryWarning = nearExpiry
                ? $"'{line.ProductName}' batch '{batch.BatchNo}' expires on {batch.ExpiryDate:yyyy-MM-dd}."
                : null
        };
    }
}
