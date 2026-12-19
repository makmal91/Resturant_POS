using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using POSSystem.API.Authorization;
using POSSystem.API.Extensions;
using POSSystem.Application.Common.Constants;
using POSSystem.Application.Medical.DTOs;
using POSSystem.Application.Medical.Interfaces;

namespace POSSystem.API.Controllers;

[Authorize]
[ApiController]
[Route("api/medicine-companies")]
public class MedicineCompaniesController : ControllerBase
{
    private readonly IMedicineMasterService _service;

    public MedicineCompaniesController(IMedicineMasterService service) => _service = service;

    [HttpGet]
    public async Task<IActionResult> Get(
        [FromQuery] int? branchId,
        [FromQuery] int? businessId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 25,
        [FromQuery] string? search = null,
        [FromQuery] bool? isActive = null)
    {
        var biz = this.ResolveBusinessId(businessId);
        var branch = this.ResolveBranchId(branchId);
        if (branch < 0) return BadRequest(new { message = "branchId is required." });

        try
        {
            var result = await _service.GetCompaniesPagedAsync(biz, branch, page, pageSize, search, isActive);
            return Ok(new
            {
                items = result.Data,
                totalRecords = result.TotalRecords,
                totalPages = result.TotalPages,
                currentPage = result.CurrentPage,
                pageSize
            });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id, [FromQuery] int branchId, [FromQuery] int? businessId)
    {
        var row = await _service.GetCompanyAsync(id, this.ResolveBusinessId(businessId), this.ResolveBranchId(branchId));
        return row == null ? NotFound() : Ok(row);
    }

    [HttpPost]
    [RequirePermission(PermissionModules.MedicineCompanies, PermissionActions.Create)]
    public async Task<IActionResult> Create([FromBody] SaveMedicineMasterDto dto)
    {
        dto.BusinessId = this.ResolveBusinessId(dto.BusinessId);
        dto.BranchId = this.ResolveBranchId(dto.BranchId);
        try { return Ok(await _service.CreateCompanyAsync(dto)); }
        catch (InvalidOperationException ex) { return BadRequest(new { message = ex.Message }); }
    }

    [HttpPut("{id:int}")]
    [RequirePermission(PermissionModules.MedicineCompanies, PermissionActions.Edit)]
    public async Task<IActionResult> Update(int id, [FromBody] SaveMedicineMasterDto dto)
    {
        dto.BusinessId = this.ResolveBusinessId(dto.BusinessId);
        dto.BranchId = this.ResolveBranchId(dto.BranchId);
        try { return Ok(await _service.UpdateCompanyAsync(id, dto)); }
        catch (InvalidOperationException ex) { return BadRequest(new { message = ex.Message }); }
    }

    [HttpDelete("{id:int}")]
    [RequirePermission(PermissionModules.MedicineCompanies, PermissionActions.Delete)]
    public async Task<IActionResult> Delete(int id, [FromQuery] int branchId, [FromQuery] int? businessId)
    {
        try
        {
            await _service.DeleteCompanyAsync(id, this.ResolveBusinessId(businessId), this.ResolveBranchId(branchId));
            return NoContent();
        }
        catch (InvalidOperationException ex) { return BadRequest(new { message = ex.Message }); }
    }
}

[Authorize]
[ApiController]
[Route("api/medicine-generics")]
public class MedicineGenericsController : ControllerBase
{
    private readonly IMedicineMasterService _service;

    public MedicineGenericsController(IMedicineMasterService service) => _service = service;

    [HttpGet]
    public async Task<IActionResult> Get(
        [FromQuery] int? branchId,
        [FromQuery] int? businessId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 25,
        [FromQuery] string? search = null,
        [FromQuery] bool? isActive = null)
    {
        var biz = this.ResolveBusinessId(businessId);
        var branch = this.ResolveBranchId(branchId);
        if (branch < 0) return BadRequest(new { message = "branchId is required." });

        try
        {
            var result = await _service.GetGenericsPagedAsync(biz, branch, page, pageSize, search, isActive);
            return Ok(new
            {
                items = result.Data,
                totalRecords = result.TotalRecords,
                totalPages = result.TotalPages,
                currentPage = result.CurrentPage,
                pageSize
            });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id, [FromQuery] int branchId, [FromQuery] int? businessId)
    {
        var row = await _service.GetGenericAsync(id, this.ResolveBusinessId(businessId), this.ResolveBranchId(branchId));
        return row == null ? NotFound() : Ok(row);
    }

    [HttpPost]
    [RequirePermission(PermissionModules.MedicineGenerics, PermissionActions.Create)]
    public async Task<IActionResult> Create([FromBody] SaveMedicineMasterDto dto)
    {
        dto.BusinessId = this.ResolveBusinessId(dto.BusinessId);
        dto.BranchId = this.ResolveBranchId(dto.BranchId);
        try { return Ok(await _service.CreateGenericAsync(dto)); }
        catch (InvalidOperationException ex) { return BadRequest(new { message = ex.Message }); }
    }

    [HttpPut("{id:int}")]
    [RequirePermission(PermissionModules.MedicineGenerics, PermissionActions.Edit)]
    public async Task<IActionResult> Update(int id, [FromBody] SaveMedicineMasterDto dto)
    {
        dto.BusinessId = this.ResolveBusinessId(dto.BusinessId);
        dto.BranchId = this.ResolveBranchId(dto.BranchId);
        try { return Ok(await _service.UpdateGenericAsync(id, dto)); }
        catch (InvalidOperationException ex) { return BadRequest(new { message = ex.Message }); }
    }

    [HttpDelete("{id:int}")]
    [RequirePermission(PermissionModules.MedicineGenerics, PermissionActions.Delete)]
    public async Task<IActionResult> Delete(int id, [FromQuery] int branchId, [FromQuery] int? businessId)
    {
        try
        {
            await _service.DeleteGenericAsync(id, this.ResolveBusinessId(businessId), this.ResolveBranchId(branchId));
            return NoContent();
        }
        catch (InvalidOperationException ex) { return BadRequest(new { message = ex.Message }); }
    }
}
