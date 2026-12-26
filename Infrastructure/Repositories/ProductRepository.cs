using Microsoft.EntityFrameworkCore;
using POSSystem.Application.Common.DTOs;
using POSSystem.Application.Dashboard;
using POSSystem.Application.Product.DTOs;
using POSSystem.Application.Product.Interfaces;
using POSSystem.Domain;
using POSSystem.Infrastructure.Data;
using ProductEntity = POSSystem.Domain.Product;

namespace POSSystem.Infrastructure.Repositories;

public class ProductRepository : IProductRepository
{
    private const int MaxPageSize = 100;
    private readonly POSDbContext _context;

    public ProductRepository(POSDbContext context)
    {
        _context = context;
    }

    public async Task<PagedResultDto<ProductEntity>> SearchAsync(ProductSearchRequestDto request)
    {
        request.Page = Math.Max(1, request.Page);
        request.PageSize = Math.Clamp(request.PageSize, 1, MaxPageSize);

        var query = _context.Products
            .IgnoreQueryFilters()
            .Include(p => p.Category)
            .Include(p => p.SubCategory)
            .Include(p => p.Brand)
            .Include(p => p.Company)
            .Include(p => p.Generic)
            .Include(p => p.Branch)
            .Include(p => p.ProductTypeDefinition)
            .Include(p => p.Units.Where(u => !u.IsDeleted))
            .Include(p => p.Barcodes)
            .Include(p => p.Images)
            .Where(p => !p.IsDeleted && p.BusinessId == request.BusinessId);

        if (request.BranchId > 0)
            query = query.Where(p => p.BranchId == request.BranchId);

        if (request.CategoryId.HasValue)
            query = query.Where(p => p.CategoryId == request.CategoryId.Value);

        if (request.SubCategoryId.HasValue)
            query = query.Where(p => p.SubCategoryId == request.SubCategoryId.Value);

        if (request.BrandId.HasValue)
            query = query.Where(p => p.BrandId == request.BrandId.Value);

        if (request.Status.HasValue)
            query = query.Where(p => p.Status == request.Status.Value);

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var term = request.Search.Trim().ToLower();
            query = query.Where(p =>
                p.ProductName.ToLower().Contains(term) ||
                p.ProductCode.ToLower().Contains(term) ||
                p.SKU.ToLower().Contains(term) ||
                p.Barcodes.Any(b => !b.IsDeleted && b.BarcodeValue.ToLower().Contains(term)));
        }

        var totalRecords = await query.CountAsync();
        var totalPages = totalRecords == 0 ? 0 : (int)Math.Ceiling(totalRecords / (double)request.PageSize);
        if (totalPages > 0 && request.Page > totalPages)
            request.Page = totalPages;

        var descending = string.Equals(request.SortDirection, "desc", StringComparison.OrdinalIgnoreCase);
        var orderedQuery = (request.SortBy ?? "productName").ToLowerInvariant() switch
        {
            "productcode" or "code" => descending ? query.OrderByDescending(p => p.ProductCode) : query.OrderBy(p => p.ProductCode),
            "sku" => descending ? query.OrderByDescending(p => p.SKU) : query.OrderBy(p => p.SKU),
            "categoryname" or "category" => descending ? query.OrderByDescending(p => p.Category!.Name) : query.OrderBy(p => p.Category!.Name),
            "sellingprice" or "price" => descending ? query.OrderByDescending(p => p.SellingPrice) : query.OrderBy(p => p.SellingPrice),
            "status" => descending ? query.OrderByDescending(p => p.Status) : query.OrderBy(p => p.Status),
            "branchname" => descending ? query.OrderByDescending(p => p.Branch!.Name) : query.OrderBy(p => p.Branch!.Name),
            "id" => descending ? query.OrderByDescending(p => p.Id) : query.OrderBy(p => p.Id),
            "createdat" or "CreatedAt" => descending ? query.OrderByDescending(p => p.CreatedAt) : query.OrderBy(p => p.CreatedAt),
            _ => descending ? query.OrderByDescending(p => p.ProductName) : query.OrderBy(p => p.ProductName),
        };

        var data = await orderedQuery
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .ToListAsync();

        return new PagedResultDto<ProductEntity>
        {
            Data = data,
            TotalRecords = totalRecords,
            TotalPages = totalPages,
            CurrentPage = request.Page
        };
    }

    public Task<ProductEntity?> GetByIdAsync(int id, int businessId, int branchId)
    {
        var query = _context.Products
            .IgnoreQueryFilters()
            .Include(p => p.Category)
            .Include(p => p.SubCategory)
            .Include(p => p.Brand)
            .Include(p => p.Company)
            .Include(p => p.Generic)
            .Include(p => p.KitchenSection)
            .Include(p => p.TaxRate)
            .Include(p => p.ProductTypeDefinition)
            .Include(p => p.Branch)
            .Include(p => p.Units.Where(u => !u.IsDeleted))
            .Include(p => p.Variants.Where(v => !v.IsDeleted))
            .Include(p => p.Barcodes.Where(b => !b.IsDeleted))
            .Include(p => p.Images.Where(i => !i.IsDeleted))
            .Where(p => p.Id == id && !p.IsDeleted && p.BusinessId == businessId);

        if (branchId > 0)
            query = query.Where(p => p.BranchId == branchId);

        return query.FirstOrDefaultAsync();
    }

    public Task<bool> ProductCodeExistsAsync(string productCode, int businessId, int branchId, int? excludeProductId = null)
    {
        var normalized = productCode.Trim().ToLower();
        return _context.Products
            .IgnoreQueryFilters()
            .AnyAsync(p =>
                !p.IsDeleted &&
                p.BusinessId == businessId &&
                p.BranchId == branchId &&
                p.ProductCode.ToLower() == normalized &&
                (!excludeProductId.HasValue || p.Id != excludeProductId.Value));
    }

    public Task<ProductBarcode?> FindBarcodeAsync(string barcodeValue, int businessId, int branchId)
    {
        // No ToLower(): the column collation is case-insensitive, and wrapping the column would stop SQL Server using the barcode index.
        var normalized = barcodeValue.Trim();
        return _context.ProductBarcodes
            .Include(b => b.Product)
            .Where(b => !b.IsDeleted
                && b.BusinessId == businessId
                && b.BranchId == branchId
                && !b.Product.IsDeleted
                && b.Product.Status
                && b.BarcodeValue == normalized)
            .FirstOrDefaultAsync();
    }

    public Task<bool> BarcodeExistsAsync(string barcodeValue, int businessId, int branchId, int? excludeBarcodeId = null)
    {
        var normalized = barcodeValue.Trim();
        return _context.ProductBarcodes
            .IgnoreQueryFilters()
            .AnyAsync(b =>
                !b.IsDeleted &&
                b.BusinessId == businessId &&
                b.BranchId == branchId &&
                b.BarcodeValue == normalized &&
                (!excludeBarcodeId.HasValue || b.Id != excludeBarcodeId.Value));
    }

    public Task<bool> CategoryExistsAsync(int categoryId, int businessId, int branchId)
    {
        return _context.MenuCategories
            .IgnoreQueryFilters()
            .AnyAsync(c => !c.IsDeleted && c.Id == categoryId && c.BusinessId == businessId && c.BranchId == branchId);
    }

    public Task<bool> SubCategoryBelongsToCategoryAsync(int subCategoryId, int categoryId, int businessId, int branchId)
    {
        return _context.SubCategories
            .IgnoreQueryFilters()
            .AnyAsync(s =>
                !s.IsDeleted &&
                s.Id == subCategoryId &&
                s.CategoryId == categoryId &&
                s.BusinessId == businessId &&
                s.BranchId == branchId);
    }

    public Task<bool> BrandExistsAsync(int brandId, int businessId, int branchId)
    {
        return _context.Brands
            .IgnoreQueryFilters()
            .AnyAsync(b => !b.IsDeleted && b.Id == brandId && b.BusinessId == businessId && b.BranchId == branchId);
    }

    public async Task<Dictionary<int, (bool AllowNegativeStock, bool EnableLowStockAlert, decimal? LowStockAlertLevel)>> GetStockSettingsByIdsAsync(
        int businessId, int branchId, IEnumerable<int> productIds)
    {
        var ids = productIds.Distinct().ToList();
        if (ids.Count == 0)
            return new Dictionary<int, (bool, bool, decimal?)>();

        var rows = await _context.Products
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(p => ids.Contains(p.Id)
                        && p.BusinessId == businessId
                        && p.BranchId == branchId
                        && !p.IsDeleted)
            .Select(p => new
            {
                p.Id,
                p.AllowNegativeStock,
                p.EnableLowStockAlert,
                p.LowStockAlertLevel
            })
            .ToListAsync();

        return rows.ToDictionary(
            p => p.Id,
            p => (p.AllowNegativeStock, p.EnableLowStockAlert, p.LowStockAlertLevel));
    }

    public async Task<Dictionary<int, decimal>> GetCostPricesByIdsAsync(int businessId, int branchId, IEnumerable<int> productIds)
    {
        var ids = productIds.Distinct().ToList();
        if (ids.Count == 0)
            return new Dictionary<int, decimal>();

        var rows = await _context.Products
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(p => ids.Contains(p.Id)
                        && p.BusinessId == businessId
                        && p.BranchId == branchId
                        && !p.IsDeleted)
            .Select(p => new { p.Id, p.CostPrice })
            .ToListAsync();

        // Average cost from the stock ledger; the price on the product only until something is bought.
        var movements = (await _context.StockLedgerEntries
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Where(e => ids.Contains(e.ProductId)
                            && e.BusinessId == businessId
                            && e.BranchId == branchId
                            && !e.IsDeleted)
                .OrderBy(e => e.Id)
                .Select(e => new { e.ProductId, e.Type, e.QuantityInBaseUnit, e.TotalAmount })
                .ToListAsync())
            .ToLookup(e => e.ProductId,
                e => new StockValuation.Movement(e.Type, e.QuantityInBaseUnit, e.TotalAmount));

        return rows.ToDictionary(p => p.Id, p => StockValuation.UnitCost(movements[p.Id], p.CostPrice));
    }

    public async Task AddAsync(ProductEntity product)
    {
        await _context.Products.AddAsync(product);
    }

    public Task<ProductImage?> GetImageByIdAsync(int productId, int imageId, int businessId, int branchId)
    {
        return _context.ProductImages
            .IgnoreQueryFilters()
            .Where(i =>
                i.Id == imageId &&
                i.ProductId == productId &&
                !i.IsDeleted &&
                i.BusinessId == businessId &&
                i.BranchId == branchId)
            .FirstOrDefaultAsync();
    }

    public Task<ProductImage?> GetPrimaryImageAsync(int productId, int businessId, int branchId)
    {
        return _context.ProductImages
            .IgnoreQueryFilters()
            .Where(i =>
                i.ProductId == productId &&
                !i.IsDeleted &&
                i.BusinessId == businessId &&
                i.BranchId == branchId)
            .OrderByDescending(i => i.IsPrimary)
            .ThenBy(i => i.SortOrder)
            .ThenBy(i => i.Id)
            .FirstOrDefaultAsync();
    }

    public void RemoveImage(ProductImage image)
    {
        _context.ProductImages.Remove(image);
    }

    public Task SaveChangesAsync()
    {
        return _context.SaveChangesAsync();
    }
}
