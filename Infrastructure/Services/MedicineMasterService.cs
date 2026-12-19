using Microsoft.EntityFrameworkCore;
using POSSystem.Application.Common.DTOs;
using POSSystem.Application.Medical.DTOs;
using POSSystem.Application.Medical.Interfaces;
using POSSystem.Domain;
using POSSystem.Infrastructure.Data;

namespace POSSystem.Infrastructure.Services;

public class MedicineMasterService : IMedicineMasterService
{
    private const int MaxPageSize = 100;
    private readonly POSDbContext _db;

    public MedicineMasterService(POSDbContext db) => _db = db;

    public async Task<PagedResultDto<MedicineMasterDto>> GetCompaniesPagedAsync(
        int businessId, int branchId, int page, int pageSize, string? search = null, bool? isActive = null)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, MaxPageSize);
        var q = _db.MedicineCompanies.AsNoTracking()
            .Where(c => !c.IsDeleted && c.BusinessId == businessId);
        if (branchId > 0) q = q.Where(c => c.BranchId == branchId);
        if (isActive.HasValue) q = q.Where(c => c.IsActive == isActive.Value);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            q = q.Where(c => c.Name.ToLower().Contains(term));
        }

        var total = await q.CountAsync();
        var pages = total == 0 ? 0 : (int)Math.Ceiling(total / (double)pageSize);
        if (pages > 0 && page > pages) page = pages;

        var data = await q.Include(c => c.Branch).OrderBy(c => c.Name)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

        return new PagedResultDto<MedicineMasterDto>
        {
            Data = data.Select(c => Map(c.Id, c.Name, null, c.IsActive, c.BranchId, c.Branch?.Name)).ToList(),
            TotalRecords = total,
            TotalPages = pages,
            CurrentPage = page
        };
    }

    public async Task<MedicineMasterDto?> GetCompanyAsync(int id, int businessId, int branchId)
    {
        var row = await _db.MedicineCompanies.AsNoTracking()
            .Include(c => c.Branch)
            .FirstOrDefaultAsync(c => c.Id == id && c.BusinessId == businessId && !c.IsDeleted
                && (branchId <= 0 || c.BranchId == branchId));
        return row == null ? null : Map(row.Id, row.Name, null, row.IsActive, row.BranchId, row.Branch?.Name);
    }

    public async Task<MedicineMasterDto> CreateCompanyAsync(SaveMedicineMasterDto dto)
    {
        Validate(dto);
        if (await _db.MedicineCompanies.AnyAsync(c =>
                !c.IsDeleted && c.BusinessId == dto.BusinessId && c.BranchId == dto.BranchId
                && c.Name.ToLower() == dto.Name.Trim().ToLower()))
            throw new InvalidOperationException("Company name must be unique within the branch.");

        var entity = new MedicineCompany
        {
            Name = dto.Name.Trim(),
            IsActive = dto.IsActive,
            BusinessId = dto.BusinessId,
            BranchId = dto.BranchId,
            CreatedAt = DateTime.UtcNow
        };
        _db.MedicineCompanies.Add(entity);
        await _db.SaveChangesAsync();
        return (await GetCompanyAsync(entity.Id, dto.BusinessId, dto.BranchId))!;
    }

    public async Task<MedicineMasterDto> UpdateCompanyAsync(int id, SaveMedicineMasterDto dto)
    {
        Validate(dto);
        var entity = await _db.MedicineCompanies.FirstOrDefaultAsync(c =>
            c.Id == id && c.BusinessId == dto.BusinessId && c.BranchId == dto.BranchId && !c.IsDeleted)
            ?? throw new InvalidOperationException("Company not found.");

        if (await _db.MedicineCompanies.AnyAsync(c =>
                !c.IsDeleted && c.Id != id && c.BusinessId == dto.BusinessId && c.BranchId == dto.BranchId
                && c.Name.ToLower() == dto.Name.Trim().ToLower()))
            throw new InvalidOperationException("Company name must be unique within the branch.");

        entity.Name = dto.Name.Trim();
        entity.IsActive = dto.IsActive;
        entity.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return (await GetCompanyAsync(id, dto.BusinessId, dto.BranchId))!;
    }

    public async Task DeleteCompanyAsync(int id, int businessId, int branchId)
    {
        var entity = await _db.MedicineCompanies.FirstOrDefaultAsync(c =>
            c.Id == id && c.BusinessId == businessId && c.BranchId == branchId && !c.IsDeleted)
            ?? throw new InvalidOperationException("Company not found.");
        entity.IsDeleted = true;
        entity.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
    }

    public async Task<PagedResultDto<MedicineMasterDto>> GetGenericsPagedAsync(
        int businessId, int branchId, int page, int pageSize, string? search = null, bool? isActive = null)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, MaxPageSize);
        var q = _db.MedicineGenerics.AsNoTracking()
            .Where(c => !c.IsDeleted && c.BusinessId == businessId);
        if (branchId > 0) q = q.Where(c => c.BranchId == branchId);
        if (isActive.HasValue) q = q.Where(c => c.IsActive == isActive.Value);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            q = q.Where(c => c.Name.ToLower().Contains(term) || c.Description.ToLower().Contains(term));
        }

        var total = await q.CountAsync();
        var pages = total == 0 ? 0 : (int)Math.Ceiling(total / (double)pageSize);
        if (pages > 0 && page > pages) page = pages;

        var data = await q.Include(c => c.Branch).OrderBy(c => c.Name)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

        return new PagedResultDto<MedicineMasterDto>
        {
            Data = data.Select(c => Map(c.Id, c.Name, c.Description, c.IsActive, c.BranchId, c.Branch?.Name)).ToList(),
            TotalRecords = total,
            TotalPages = pages,
            CurrentPage = page
        };
    }

    public async Task<MedicineMasterDto?> GetGenericAsync(int id, int businessId, int branchId)
    {
        var row = await _db.MedicineGenerics.AsNoTracking()
            .Include(c => c.Branch)
            .FirstOrDefaultAsync(c => c.Id == id && c.BusinessId == businessId && !c.IsDeleted
                && (branchId <= 0 || c.BranchId == branchId));
        return row == null ? null : Map(row.Id, row.Name, row.Description, row.IsActive, row.BranchId, row.Branch?.Name);
    }

    public async Task<MedicineMasterDto> CreateGenericAsync(SaveMedicineMasterDto dto)
    {
        Validate(dto);
        if (await _db.MedicineGenerics.AnyAsync(c =>
                !c.IsDeleted && c.BusinessId == dto.BusinessId && c.BranchId == dto.BranchId
                && c.Name.ToLower() == dto.Name.Trim().ToLower()))
            throw new InvalidOperationException("Generic name must be unique within the branch.");

        var entity = new MedicineGeneric
        {
            Name = dto.Name.Trim(),
            Description = dto.Description?.Trim() ?? string.Empty,
            IsActive = dto.IsActive,
            BusinessId = dto.BusinessId,
            BranchId = dto.BranchId,
            CreatedAt = DateTime.UtcNow
        };
        _db.MedicineGenerics.Add(entity);
        await _db.SaveChangesAsync();
        return (await GetGenericAsync(entity.Id, dto.BusinessId, dto.BranchId))!;
    }

    public async Task<MedicineMasterDto> UpdateGenericAsync(int id, SaveMedicineMasterDto dto)
    {
        Validate(dto);
        var entity = await _db.MedicineGenerics.FirstOrDefaultAsync(c =>
            c.Id == id && c.BusinessId == dto.BusinessId && c.BranchId == dto.BranchId && !c.IsDeleted)
            ?? throw new InvalidOperationException("Generic not found.");

        if (await _db.MedicineGenerics.AnyAsync(c =>
                !c.IsDeleted && c.Id != id && c.BusinessId == dto.BusinessId && c.BranchId == dto.BranchId
                && c.Name.ToLower() == dto.Name.Trim().ToLower()))
            throw new InvalidOperationException("Generic name must be unique within the branch.");

        entity.Name = dto.Name.Trim();
        entity.Description = dto.Description?.Trim() ?? string.Empty;
        entity.IsActive = dto.IsActive;
        entity.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return (await GetGenericAsync(id, dto.BusinessId, dto.BranchId))!;
    }

    public async Task DeleteGenericAsync(int id, int businessId, int branchId)
    {
        var entity = await _db.MedicineGenerics.FirstOrDefaultAsync(c =>
            c.Id == id && c.BusinessId == businessId && c.BranchId == branchId && !c.IsDeleted)
            ?? throw new InvalidOperationException("Generic not found.");
        entity.IsDeleted = true;
        entity.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
    }

    private static void Validate(SaveMedicineMasterDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Name))
            throw new InvalidOperationException("Name is required.");
        if (dto.BranchId <= 0)
            throw new InvalidOperationException("BranchId is required.");
    }

    private static MedicineMasterDto Map(int id, string name, string? description, bool isActive, int branchId, string? branchName) =>
        new()
        {
            Id = id,
            Name = name,
            Description = description,
            IsActive = isActive,
            BranchId = branchId,
            BranchName = branchName ?? string.Empty
        };
}
