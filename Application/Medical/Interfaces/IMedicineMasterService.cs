using POSSystem.Application.Common.DTOs;
using POSSystem.Application.Medical.DTOs;

namespace POSSystem.Application.Medical.Interfaces;

public interface IMedicineMasterService
{
    Task<PagedResultDto<MedicineMasterDto>> GetCompaniesPagedAsync(
        int businessId, int branchId, int page, int pageSize, string? search = null, bool? isActive = null);

    Task<MedicineMasterDto?> GetCompanyAsync(int id, int businessId, int branchId);
    Task<MedicineMasterDto> CreateCompanyAsync(SaveMedicineMasterDto dto);
    Task<MedicineMasterDto> UpdateCompanyAsync(int id, SaveMedicineMasterDto dto);
    Task DeleteCompanyAsync(int id, int businessId, int branchId);

    Task<PagedResultDto<MedicineMasterDto>> GetGenericsPagedAsync(
        int businessId, int branchId, int page, int pageSize, string? search = null, bool? isActive = null);

    Task<MedicineMasterDto?> GetGenericAsync(int id, int businessId, int branchId);
    Task<MedicineMasterDto> CreateGenericAsync(SaveMedicineMasterDto dto);
    Task<MedicineMasterDto> UpdateGenericAsync(int id, SaveMedicineMasterDto dto);
    Task DeleteGenericAsync(int id, int businessId, int branchId);
}
