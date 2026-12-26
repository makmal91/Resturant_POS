using Microsoft.EntityFrameworkCore;
using POSSystem.Application.Returns;
using POSSystem.Domain;
using POSSystem.Infrastructure.Data;

namespace POSSystem.Infrastructure.Repositories;

public class ReturnRepository : IReturnRepository
{
    private const int SourceLimit = 20;
    private readonly POSDbContext _db;

    public ReturnRepository(POSDbContext db) => _db = db;

    public async Task AddAsync(ReturnNote note) => await _db.ReturnNotes.AddAsync(note);

    public Task SaveChangesAsync() => _db.SaveChangesAsync();

    private IQueryable<ReturnNote> Notes(ReturnType type, int businessId, int branchId)
    {
        var query = _db.ReturnNotes.Where(n => n.Type == type && n.BusinessId == businessId && !n.IsDeleted);
        return branchId > 0 ? query.Where(n => n.BranchId == branchId) : query;
    }

    public Task<bool> HasReturnsAsync(ReturnType type, int sourceId, int businessId, int branchId) =>
        Notes(type, businessId, branchId).AnyAsync(n => n.SourceId == sourceId);

    public Task<List<ReturnNote>> GetForSourceAsync(ReturnType type, int sourceId, int businessId, int branchId) =>
        Notes(type, businessId, branchId).Include(n => n.Items).Where(n => n.SourceId == sourceId).ToListAsync();

    public Task<ReturnNote?> GetByIdAsync(ReturnType type, int id, int businessId, int branchId) =>
        Notes(type, businessId, branchId).Include(n => n.Items).FirstOrDefaultAsync(n => n.Id == id);

    public async Task<(List<ReturnNote> Rows, int Total)> GetPagedAsync(
        ReturnType type, int businessId, int branchId, ReturnListQueryDto query)
    {
        var (page, pageSize) = query.Normalize();
        var rows = Notes(type, businessId, branchId);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            rows = rows.Where(n =>
                n.ReturnNo.Contains(term) || n.SourceNo.Contains(term) || n.PartyName.Contains(term));
        }

        var total = await rows.CountAsync();
        var desc = query.IsDescending() || string.IsNullOrWhiteSpace(query.SortBy);
        rows = query.SortBy?.ToLowerInvariant() switch
        {
            "returnno" => desc ? rows.OrderByDescending(n => n.ReturnNo) : rows.OrderBy(n => n.ReturnNo),
            "sourceno" => desc ? rows.OrderByDescending(n => n.SourceNo) : rows.OrderBy(n => n.SourceNo),
            "partyname" => desc ? rows.OrderByDescending(n => n.PartyName) : rows.OrderBy(n => n.PartyName),
            "totalamount" => desc ? rows.OrderByDescending(n => n.TotalAmount) : rows.OrderBy(n => n.TotalAmount),
            _ => desc ? rows.OrderByDescending(n => n.ReturnDate) : rows.OrderBy(n => n.ReturnDate),
        };

        var list = await rows.Skip((page - 1) * pageSize).Take(pageSize).Include(n => n.Items).ToListAsync();
        return (list, total);
    }

    public async Task<List<ReturnSourceOptionDto>> SearchSourcesAsync(
        ReturnType type, int businessId, int branchId, string? search)
    {
        var term = search?.Trim() ?? string.Empty;

        if (type == ReturnType.Sale)
            return await _db.SaleInvoices.AsNoTracking()
                .Where(i => i.BusinessId == businessId && i.BranchId == branchId && !i.IsDeleted
                            && i.Status == SaleInvoiceStatus.Completed
                            && (term == "" || i.InvoiceNo.Contains(term)
                                || (i.Customer != null && i.Customer.Name.Contains(term))))
                .OrderByDescending(i => i.SaleDate)
                .Take(SourceLimit)
                .Select(i => new ReturnSourceOptionDto
                {
                    Id = i.Id,
                    InvoiceNo = i.InvoiceNo,
                    Date = i.SaleDate,
                    PartyName = i.Customer != null ? i.Customer.Name : "Walk-In",
                    Total = i.GrandTotal
                })
                .ToListAsync();

        return await _db.Purchases.AsNoTracking()
            .Where(p => p.BusinessId == businessId && p.BranchId == branchId && !p.IsDeleted
                        && p.Status == PurchaseStatus.Posted
                        && (term == "" || p.InvoiceNo.Contains(term) || p.Supplier.Name.Contains(term)))
            .OrderByDescending(p => p.PurchaseDate)
            .Take(SourceLimit)
            .Select(p => new ReturnSourceOptionDto
            {
                Id = p.Id,
                InvoiceNo = p.InvoiceNo,
                Date = p.PurchaseDate,
                PartyName = p.Supplier.Name,
                Total = p.TotalAmount
            })
            .ToListAsync();
    }

    public async Task<Dictionary<int, string>> GetBaseUnitNamesAsync(IReadOnlyCollection<int> productIds) =>
        (await _db.ProductUnits.IgnoreQueryFilters()
            .Where(u => productIds.Contains(u.ProductId) && u.IsBaseUnit)
            .OrderBy(u => u.IsDeleted)
            .Select(u => new { u.ProductId, u.UnitName })
            .ToListAsync())
        .GroupBy(u => u.ProductId)
        .ToDictionary(g => g.Key, g => g.First().UnitName);

    public async Task<(Dictionary<int, string> Products, Dictionary<int, string> Units)> GetNamesAsync(
        IReadOnlyCollection<int> productIds, IReadOnlyCollection<int> unitIds)
    {
        // Invoices keep showing a product that was deleted since.
        var products = await _db.Products.IgnoreQueryFilters().Where(p => productIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, p => p.ProductName);
        var units = await _db.ProductUnits.IgnoreQueryFilters().Where(u => unitIds.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => u.UnitName);
        return (products, units);
    }
}
