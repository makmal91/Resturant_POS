using POSSystem.Application.Tables.DTOs;

namespace POSSystem.Application.Tables.Interfaces;

public interface ITableManagementService
{
    Task EnsureEnabledAsync(int? branchId);

    Task<IReadOnlyList<TableDto>> GetFloorAsync(int businessId, int branchId);
    Task<TableDto> CreateTableAsync(CreateTableDto dto);
    Task<TableDto> UpdateTableAsync(int tableId, UpdateTableDto dto, int businessId, int branchId);
    Task DeleteTableAsync(int tableId, int businessId, int branchId);

    Task<TableOrderDto> OpenTableAsync(int tableId, OpenTableRequest request, int businessId, int branchId);
    Task<TableOrderDto> GetActiveOrderAsync(int tableId, int businessId, int branchId);
    Task<TableOrderDto> AddItemsAsync(int orderId, IReadOnlyList<AddTableOrderItemRequest> items, int businessId, int branchId);
    Task<TableOrderDto> HoldOrderAsync(int orderId, int businessId, int branchId);
    Task<TableOrderDto> ResumeOrderAsync(int orderId, int businessId, int branchId);
    Task<TableOrderDto> CloseOrderAsync(int orderId, int businessId, int branchId);
    /// <summary>Close table order after POS payment and link SaleInvoiceId (feature-flag gated).</summary>
    Task SettleOrderForSaleAsync(int orderId, int saleInvoiceId, int businessId, int branchId);
    Task<TableOrderDto> TransferTableAsync(int orderId, TransferTableRequest request, int businessId, int branchId);
    Task<TableOrderDto> MergeTablesAsync(MergeTablesRequest request, int businessId, int branchId);
    Task<TableOrderDto> SplitBillAsync(int orderId, SplitBillRequest request, int businessId, int branchId);
    Task ReserveTableAsync(int tableId, ReserveTableRequest request, int businessId, int branchId);
    Task UnreserveTableAsync(int tableId, int businessId, int branchId);
}
