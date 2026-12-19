using POSSystem.Application.Common.DTOs;
using POSSystem.Application.Packing.DTOs;

namespace POSSystem.Application.Packing.Interfaces;

/// <summary>
/// Packing: turns raw materials into stock of a packed (own-stock) product using its recipe.
/// </summary>
public interface IPackingService
{
    Task<PackingListResultDto> GetPagedAsync(int businessId, int branchId, PagedListQueryDto query);
    Task<PackingDto?> GetByIdAsync(int id, int businessId, int branchId);
    Task<IReadOnlyList<PackableProductDto>> GetPackableProductsAsync(int businessId, int branchId);
    Task<IReadOnlyList<PackingMaterialOptionDto>> GetMaterialOptionsAsync(int businessId, int branchId);
    Task<PackingDto> CreateAsync(SavePackingDto dto);
    Task CancelAsync(int id, int businessId, int branchId);
}
