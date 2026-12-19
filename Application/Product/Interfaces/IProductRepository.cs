using POSSystem.Application.Common.DTOs;
using POSSystem.Application.Product.DTOs;
using ProductEntity = POSSystem.Domain.Product;

namespace POSSystem.Application.Product.Interfaces;

public interface IProductRepository
{
    Task<PagedResultDto<ProductEntity>> SearchAsync(ProductSearchRequestDto request);
    Task<ProductEntity?> GetByIdAsync(int id, int businessId, int branchId);
    Task<bool> ProductCodeExistsAsync(string productCode, int businessId, int branchId, int? excludeProductId = null);
    Task<bool> BarcodeExistsAsync(string barcodeValue, int businessId, int branchId, int? excludeBarcodeId = null);
    Task<POSSystem.Domain.ProductBarcode?> FindBarcodeAsync(string barcodeValue, int businessId, int branchId);
    Task<bool> CategoryExistsAsync(int categoryId, int businessId, int branchId);
    Task<bool> SubCategoryBelongsToCategoryAsync(int subCategoryId, int categoryId, int businessId, int branchId);
    Task<bool> BrandExistsAsync(int brandId, int businessId, int branchId);
    Task<Dictionary<int, (bool AllowNegativeStock, bool EnableLowStockAlert, decimal? LowStockAlertLevel)>> GetStockSettingsByIdsAsync(
        int businessId, int branchId, IEnumerable<int> productIds);
    Task<Dictionary<int, decimal>> GetCostPricesByIdsAsync(int businessId, int branchId, IEnumerable<int> productIds);
    Task AddAsync(ProductEntity product);
    Task<POSSystem.Domain.ProductImage?> GetImageByIdAsync(int productId, int imageId, int businessId, int branchId);
    Task<POSSystem.Domain.ProductImage?> GetPrimaryImageAsync(int productId, int businessId, int branchId);
    void RemoveImage(POSSystem.Domain.ProductImage image);
    Task SaveChangesAsync();
}
