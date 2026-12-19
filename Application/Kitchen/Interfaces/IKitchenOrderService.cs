using POSSystem.Application.Kitchen.DTOs;
using POSSystem.Domain;

namespace POSSystem.Application.Kitchen.Interfaces;

public interface IKitchenOrderService
{
    Task<bool> IsKitchenEnabledAsync(int? branchId);
    Task<bool> IsKotPrintEnabledAsync(int? branchId);

    Task<KitchenOrder?> CreateFromSaleAsync(SaleInvoice invoice);
    /// <summary>
    /// On payment: link existing kitchen tickets to the sale and mark them Ready.
    /// Creates a Ready ticket only when kitchen items exist and none were fired yet.
    /// </summary>
    Task CompleteForSaleAsync(SaleInvoice invoice, int? priorKitchenOrderId = null);

    Task<KitchenOrder?> CreateFromTableItemsAsync(
        int tableOrderId,
        int businessId,
        int branchId,
        IReadOnlyList<(int ProductId, decimal Qty, string? Notes)> items);

    /// <summary>Fire kitchen ticket from POS cart (no sale / table required).</summary>
    Task<KitchenOrder?> CreateFromPosItemsAsync(
        int businessId,
        int branchId,
        IReadOnlyList<(int ProductId, decimal Qty, string? Notes)> items);

    Task<IReadOnlyList<KitchenSectionDto>> GetSectionsAsync(int businessId, int branchId);
    Task<KitchenBoardDto> GetBoardAsync(int businessId, int branchId);
    Task<KitchenBoardItemDto?> UpdateItemStatusAsync(int itemId, KitchenOrderStatus status, int businessId, int branchId);
    Task UpdateOrderStatusAsync(int kitchenOrderId, KitchenOrderStatus status, int businessId, int branchId);
    Task<KitchenKotDto?> GetKotAsync(int kitchenOrderId, int businessId, int branchId);
    Task<KitchenKotDto?> GetKotBySaleAsync(int saleInvoiceId, int businessId, int branchId);
}
