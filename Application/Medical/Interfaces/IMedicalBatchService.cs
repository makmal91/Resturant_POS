using POSSystem.Application.Medical.DTOs;
using POSSystem.Domain;

namespace POSSystem.Application.Medical.Interfaces;

public interface IMedicalBatchService
{
    Task<bool> IsBatchTrackingEnabledAsync(int? branchId);

    Task UpsertStockAsync(
        int businessId,
        int branchId,
        int warehouseId,
        IReadOnlyList<PurchaseBatchIntakeLine> lines);

    Task AdjustStockAsync(
        int businessId,
        int branchId,
        int warehouseId,
        IReadOnlyList<(string BatchNo, int ProductId, int? VariantId, decimal QtyDeltaInBase)> adjustments);

    /// <summary>
    /// Moves batch quantity between warehouses (same BatchNo; destination batch copies expiry and rates).
    /// </summary>
    Task MoveBatchStockAsync(
        int businessId,
        int branchId,
        int fromWarehouseId,
        int toWarehouseId,
        IReadOnlyList<(string BatchNo, int ProductId, int? VariantId, decimal QtyInBase)> moves);

    Task RestoreSaleBatchesAsync(IEnumerable<SaleInvoiceItem> items);

    Task<IReadOnlyList<ProductBatchDto>> ListAvailableAsync(
        int businessId,
        int branchId,
        int productId,
        int? variantId = null,
        int? warehouseId = null,
        bool includeExpired = false);

    Task<MedicalBatchInfoDto?> GetFifoBatchAsync(
        int businessId, int branchId, int productId, int? variantId = null, int? warehouseId = null);

    /// <summary>
    /// Allocates batches (FIFO or manual), blocks expired, returns near-expiry warnings.
    /// Does not consume qty — call <see cref="ConsumeAllocatedAsync"/> after invoice save.
    /// </summary>
    Task<SaleBatchAllocationResult> AllocateForSaleAsync(
        int businessId,
        int branchId,
        int warehouseId,
        IReadOnlyList<SaleBatchRequestLine> lines);

    Task ConsumeAllocatedAsync(IReadOnlyList<SaleBatchAllocatedLine> lines);
}
