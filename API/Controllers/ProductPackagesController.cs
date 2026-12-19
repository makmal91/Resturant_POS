using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using POSSystem.API.Authorization;
using POSSystem.API.Extensions;
using POSSystem.Application.Common.Constants;
using POSSystem.Application.Common.DTOs;
using POSSystem.Application.ProductPackages.DTOs;
using POSSystem.Application.ProductPackages.Interfaces;

namespace POSSystem.API.Controllers;

[Authorize]
[ApiController]
[Route("api/product-packages")]
public class ProductPackagesController : ControllerBase
{
    private readonly IProductPackageService _packages;

    public ProductPackagesController(IProductPackageService packages) => _packages = packages;

    [HttpGet]
    [RequirePermission(PermissionModules.Products, PermissionActions.View)]
    public async Task<IActionResult> GetPaged(
        [FromQuery] PagedListQueryDto query, [FromQuery] int? businessId = null, [FromQuery] int? branchId = null)
        => Ok(await _packages.GetPagedAsync(this.ResolveBusinessId(businessId), this.ResolveBranchId(branchId), query));

    [HttpGet("components")]
    [RequirePermission(PermissionModules.Products, PermissionActions.View)]
    public async Task<IActionResult> GetComponents([FromQuery] int? businessId = null, [FromQuery] int? branchId = null)
        => Ok(await _packages.GetComponentOptionsAsync(this.ResolveBusinessId(businessId), this.ResolveBranchId(branchId)));

    [HttpGet("{id:int}")]
    [RequirePermission(PermissionModules.Products, PermissionActions.View)]
    public async Task<IActionResult> GetById(int id, [FromQuery] int? businessId = null, [FromQuery] int? branchId = null)
    {
        var package = await _packages.GetByIdAsync(id, this.ResolveBusinessId(businessId), this.ResolveBranchId(branchId));
        return package == null ? NotFound(new { message = "Package not found." }) : Ok(package);
    }

    [HttpPost]
    [RequirePermission(PermissionModules.Products, PermissionActions.Create)]
    public async Task<IActionResult> Create([FromBody] SavePackageDto dto)
    {
        try
        {
            dto.BusinessId = this.ResolveBusinessId(dto.BusinessId > 0 ? dto.BusinessId : null);
            dto.BranchId = this.ResolveBranchId(dto.BranchId > 0 ? dto.BranchId : null);
            return Ok(await _packages.CreateAsync(dto));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPut("{id:int}")]
    [RequirePermission(PermissionModules.Products, PermissionActions.Edit)]
    public async Task<IActionResult> Update(int id, [FromBody] SavePackageDto dto)
    {
        try
        {
            dto.BusinessId = this.ResolveBusinessId(dto.BusinessId > 0 ? dto.BusinessId : null);
            dto.BranchId = this.ResolveBranchId(dto.BranchId > 0 ? dto.BranchId : null);
            return Ok(await _packages.UpdateAsync(id, dto));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpDelete("{id:int}")]
    [RequirePermission(PermissionModules.Products, PermissionActions.Delete)]
    public async Task<IActionResult> Delete(int id, [FromQuery] int? businessId = null, [FromQuery] int? branchId = null)
    {
        try
        {
            await _packages.DeleteAsync(id, this.ResolveBusinessId(businessId), this.ResolveBranchId(branchId));
            return NoContent();
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }
}
