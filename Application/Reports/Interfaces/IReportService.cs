using POSSystem.Application.Reports.DTOs;

namespace POSSystem.Application.Reports.Interfaces;

public interface IReportService
{
    Task<ReportPagedResultDto<SalesReportRowDto>> GetSalesReportAsync(ReportFilterDto filter);
    Task<ReportPagedResultDto<PurchaseReportRowDto>> GetPurchaseReportAsync(ReportFilterDto filter);
    Task<ReportPagedResultDto<CustomerOutstandingRowDto>> GetCustomerOutstandingReportAsync(ReportFilterDto filter);
    Task<ReportPagedResultDto<SupplierPayableRowDto>> GetSupplierPayableReportAsync(ReportFilterDto filter);
    Task<ProfitLossReportPagedResultDto> GetProfitLossReportAsync(ReportFilterDto filter);
    Task<ProfitLossStatementDto> GetProfitLossStatementAsync(ReportFilterDto filter);
    Task<AgingReportPagedResultDto<ReceivableAgingRowDto>> GetReceivableAgingReportAsync(ReportFilterDto filter);
    Task<AgingReportPagedResultDto<PayableAgingRowDto>> GetPayableAgingReportAsync(ReportFilterDto filter);
    Task<ProductWiseSalesReportPagedResultDto> GetProductWiseSalesReportAsync(ReportFilterDto filter);

    // Restaurant (feature-flag gated in service)
    Task<ReportPagedResultDto<TableWiseSalesReportRowDto>> GetTableWiseSalesReportAsync(ReportFilterDto filter);
    Task<ReportPagedResultDto<KitchenItemSalesReportRowDto>> GetKitchenItemSalesReportAsync(ReportFilterDto filter);
    Task<ReportPagedResultDto<WaiterWiseSalesReportRowDto>> GetWaiterWiseSalesReportAsync(ReportFilterDto filter);

    // Medical (feature-flag gated in service)
    Task<ReportPagedResultDto<ExpiryReportRowDto>> GetExpiryReportAsync(ReportFilterDto filter);
    Task<ReportPagedResultDto<BatchStockReportRowDto>> GetBatchStockReportAsync(ReportFilterDto filter);
    Task<ReportPagedResultDto<FastMovingMedicineReportRowDto>> GetFastMovingMedicinesReportAsync(ReportFilterDto filter);
}
