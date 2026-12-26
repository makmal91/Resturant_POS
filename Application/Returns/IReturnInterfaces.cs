using POSSystem.Application.Common.DTOs;
using POSSystem.Domain;

namespace POSSystem.Application.Returns;

public interface IReturnRepository
{
    Task AddAsync(ReturnNote note);
    Task SaveChangesAsync();
    Task<bool> HasReturnsAsync(ReturnType type, int sourceId, int businessId, int branchId);
    Task<List<ReturnNote>> GetForSourceAsync(ReturnType type, int sourceId, int businessId, int branchId);
    Task<ReturnNote?> GetByIdAsync(ReturnType type, int id, int businessId, int branchId);
    Task<(List<ReturnNote> Rows, int Total)> GetPagedAsync(ReturnType type, int businessId, int branchId, ReturnListQueryDto query);
    Task<List<ReturnSourceOptionDto>> SearchSourcesAsync(ReturnType type, int businessId, int branchId, string? search);
    /// <summary>Product and unit names for the invoice lines, keyed by product id and unit id.</summary>
    Task<Dictionary<int, string>> GetBaseUnitNamesAsync(IReadOnlyCollection<int> productIds);
    Task<(Dictionary<int, string> Products, Dictionary<int, string> Units)> GetNamesAsync(
        IReadOnlyCollection<int> productIds, IReadOnlyCollection<int> unitIds);
}

public interface IReturnService
{
    Task<PagedResultDto<ReturnNoteDto>> GetPagedAsync(ReturnType type, int businessId, int branchId, ReturnListQueryDto query);
    Task<ReturnNoteDto?> GetByIdAsync(ReturnType type, int id, int businessId, int branchId);
    Task<List<ReturnSourceOptionDto>> SearchSourcesAsync(ReturnType type, int businessId, int branchId, string? search);
    Task<ReturnSourceDto> GetSourceAsync(ReturnType type, int sourceId, int businessId, int branchId);
    Task<ReturnNoteDto> CreateAsync(ReturnType type, CreateReturnDto dto);
}
