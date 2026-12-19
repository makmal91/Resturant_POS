using POSSystem.Application.Common.Constants;
using POSSystem.Application.ModuleSettings.Interfaces;
using POSSystem.Application.Reports.DTOs;
using POSSystem.Application.Reports.Interfaces;

namespace POSSystem.Application.Reports.Services;

public class ReportService : IReportService
{
    private readonly IReportRepository _repository;
    private readonly IModuleSettingService _moduleSettings;

    public ReportService(IReportRepository repository, IModuleSettingService moduleSettings)
    {
        _repository = repository;
        _moduleSettings = moduleSettings;
    }

    public Task<ReportPagedResultDto<SalesReportRowDto>> GetSalesReportAsync(ReportFilterDto filter)
        => _repository.GetSalesReportAsync(filter);

    public Task<ReportPagedResultDto<PurchaseReportRowDto>> GetPurchaseReportAsync(ReportFilterDto filter)
        => _repository.GetPurchaseReportAsync(filter);

    public Task<ReportPagedResultDto<CustomerOutstandingRowDto>> GetCustomerOutstandingReportAsync(ReportFilterDto filter)
        => _repository.GetCustomerOutstandingReportAsync(filter);

    public Task<ReportPagedResultDto<SupplierPayableRowDto>> GetSupplierPayableReportAsync(ReportFilterDto filter)
        => _repository.GetSupplierPayableReportAsync(filter);

    public Task<ProfitLossReportPagedResultDto> GetProfitLossReportAsync(ReportFilterDto filter)
        => _repository.GetProfitLossReportAsync(filter);

    public Task<ProfitLossStatementDto> GetProfitLossStatementAsync(ReportFilterDto filter)
        => _repository.GetProfitLossStatementAsync(filter);

    public Task<AgingReportPagedResultDto<ReceivableAgingRowDto>> GetReceivableAgingReportAsync(ReportFilterDto filter)
        => _repository.GetReceivableAgingReportAsync(filter);

    public Task<AgingReportPagedResultDto<PayableAgingRowDto>> GetPayableAgingReportAsync(ReportFilterDto filter)
        => _repository.GetPayableAgingReportAsync(filter);

    public Task<ProductWiseSalesReportPagedResultDto> GetProductWiseSalesReportAsync(ReportFilterDto filter)
        => _repository.GetProductWiseSalesReportAsync(filter);

    public async Task<ReportPagedResultDto<TableWiseSalesReportRowDto>> GetTableWiseSalesReportAsync(ReportFilterDto filter)
    {
        await EnsureRestaurantReportAsync(filter.BranchId > 0 ? filter.BranchId : null, requireTables: true);
        return await _repository.GetTableWiseSalesReportAsync(filter);
    }

    public async Task<ReportPagedResultDto<KitchenItemSalesReportRowDto>> GetKitchenItemSalesReportAsync(ReportFilterDto filter)
    {
        await EnsureRestaurantReportAsync(filter.BranchId > 0 ? filter.BranchId : null, requireKitchen: true);
        return await _repository.GetKitchenItemSalesReportAsync(filter);
    }

    public async Task<ReportPagedResultDto<WaiterWiseSalesReportRowDto>> GetWaiterWiseSalesReportAsync(ReportFilterDto filter)
    {
        await EnsureRestaurantReportAsync(filter.BranchId > 0 ? filter.BranchId : null);
        return await _repository.GetWaiterWiseSalesReportAsync(filter);
    }

    public async Task<ReportPagedResultDto<ExpiryReportRowDto>> GetExpiryReportAsync(ReportFilterDto filter)
    {
        await EnsureMedicalReportAsync(filter.BranchId > 0 ? filter.BranchId : null, requireExpiry: true);
        return await _repository.GetExpiryReportAsync(filter);
    }

    public async Task<ReportPagedResultDto<BatchStockReportRowDto>> GetBatchStockReportAsync(ReportFilterDto filter)
    {
        await EnsureMedicalReportAsync(filter.BranchId > 0 ? filter.BranchId : null, requireBatch: true);
        return await _repository.GetBatchStockReportAsync(filter);
    }

    public async Task<ReportPagedResultDto<FastMovingMedicineReportRowDto>> GetFastMovingMedicinesReportAsync(ReportFilterDto filter)
    {
        await EnsureMedicalReportAsync(filter.BranchId > 0 ? filter.BranchId : null);
        return await _repository.GetFastMovingMedicinesReportAsync(filter);
    }

    private async Task EnsureRestaurantReportAsync(int? branchId, bool requireTables = false, bool requireKitchen = false)
    {
        var enabled = await _moduleSettings.GetBool(
            ModuleSettingKeys.Restaurant,
            ModuleSettingKeys.RestaurantSettings.IsRestaurantEnabled,
            branchId);
        if (!enabled)
            throw new InvalidOperationException("Restaurant mode is disabled for this branch.");

        if (requireTables)
        {
            var tables = await _moduleSettings.GetBool(
                ModuleSettingKeys.Restaurant,
                ModuleSettingKeys.RestaurantSettings.EnableTableManagement,
                branchId);
            if (!tables)
                throw new InvalidOperationException("Table Management is disabled for this branch.");
        }

        if (requireKitchen)
        {
            var kitchen = await _moduleSettings.GetBool(
                ModuleSettingKeys.Restaurant,
                ModuleSettingKeys.RestaurantSettings.EnableKitchenOrder,
                branchId);
            if (!kitchen)
                throw new InvalidOperationException("Kitchen Order is disabled for this branch.");
        }
    }

    private async Task EnsureMedicalReportAsync(int? branchId, bool requireBatch = false, bool requireExpiry = false)
    {
        var enabled = await _moduleSettings.GetBool(
            ModuleSettingKeys.Medical,
            ModuleSettingKeys.MedicalSettings.IsMedicalEnabled,
            branchId);
        if (!enabled)
            throw new InvalidOperationException("Medical mode is disabled for this branch.");

        if (requireBatch)
        {
            var batch = await _moduleSettings.GetBool(
                ModuleSettingKeys.Medical,
                ModuleSettingKeys.MedicalSettings.EnableBatchTracking,
                branchId);
            if (!batch)
                throw new InvalidOperationException("Batch Tracking is disabled for this branch.");
        }

        if (requireExpiry)
        {
            var expiry = await _moduleSettings.GetBool(
                ModuleSettingKeys.Medical,
                ModuleSettingKeys.MedicalSettings.EnableExpiryTracking,
                branchId);
            if (!expiry)
                throw new InvalidOperationException("Expiry Tracking is disabled for this branch.");
        }
    }
}
