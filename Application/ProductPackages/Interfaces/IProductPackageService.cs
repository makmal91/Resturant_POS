using POSSystem.Application.Common.DTOs;
using POSSystem.Application.ProductPackages.DTOs;

namespace POSSystem.Application.ProductPackages.Interfaces;

/// <summary>
/// Packages / deals. A package is a Product of type "Package"; this service manages its components.
/// </summary>
public interface IProductPackageService
{
    Task<PackageListResultDto> GetPagedAsync(int businessId, int branchId, PagedListQueryDto query);
    Task<PackageDto?> GetByIdAsync(int id, int businessId, int branchId);
    Task<IReadOnlyList<PackageComponentOptionDto>> GetComponentOptionsAsync(int businessId, int branchId);
    Task<PackageDto> CreateAsync(SavePackageDto dto);
    Task<PackageDto> UpdateAsync(int id, SavePackageDto dto);
    Task DeleteAsync(int id, int businessId, int branchId);
}
