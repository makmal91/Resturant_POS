using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using POSSystem.API.Authorization;
using POSSystem.API.Extensions;
using POSSystem.Application.Common.Constants;
using POSSystem.Application.Common.DTOs;
using POSSystem.Application.Packing.DTOs;
using POSSystem.Application.Packing.Interfaces;

namespace POSSystem.API.Controllers;

[Authorize]
[ApiController]
[Route("api/packing")]
public class PackingController : ControllerBase
{
    private readonly IPackingService _packing;

    public PackingController(IPackingService packing) => _packing = packing;

    [HttpGet]
    [RequirePermission(PermissionModules.Products, PermissionActions.View)]
    public async Task<IActionResult> GetPaged(
        [FromQuery] PagedListQueryDto query, [FromQuery] int? businessId = null, [FromQuery] int? branchId = null)
    {
        try
        {
            return Ok(await _packing.GetPagedAsync(this.ResolveBusinessId(businessId), this.ResolveBranchId(branchId), query));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("products")]
    [RequirePermission(PermissionModules.Products, PermissionActions.View)]
    public async Task<IActionResult> GetPackableProducts([FromQuery] int? businessId = null, [FromQuery] int? branchId = null)
    {
        try
        {
            return Ok(await _packing.GetPackableProductsAsync(this.ResolveBusinessId(businessId), this.ResolveBranchId(branchId)));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("materials")]
    [RequirePermission(PermissionModules.Products, PermissionActions.View)]
    public async Task<IActionResult> GetMaterialOptions([FromQuery] int? businessId = null, [FromQuery] int? branchId = null)
    {
        try
        {
            return Ok(await _packing.GetMaterialOptionsAsync(this.ResolveBusinessId(businessId), this.ResolveBranchId(branchId)));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("{id:int}")]
    [RequirePermission(PermissionModules.Products, PermissionActions.View)]
    public async Task<IActionResult> GetById(int id, [FromQuery] int? businessId = null, [FromQuery] int? branchId = null)
    {
        try
        {
            var entry = await _packing.GetByIdAsync(id, this.ResolveBusinessId(businessId), this.ResolveBranchId(branchId));
            return entry == null ? NotFound(new { message = "Packing entry not found." }) : Ok(entry);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost]
    [RequirePermission(PermissionModules.Products, PermissionActions.Create)]
    public async Task<IActionResult> Create([FromBody] SavePackingDto dto)
    {
        try
        {
            dto.BusinessId = this.ResolveBusinessId(dto.BusinessId > 0 ? dto.BusinessId : null);
            dto.BranchId = this.ResolveBranchId(dto.BranchId > 0 ? dto.BranchId : null);
            return Ok(await _packing.CreateAsync(dto));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("{id:int}/cancel")]
    [RequirePermission(PermissionModules.Products, PermissionActions.Delete)]
    public async Task<IActionResult> Cancel(int id, [FromQuery] int? businessId = null, [FromQuery] int? branchId = null)
    {
        try
        {
            await _packing.CancelAsync(id, this.ResolveBusinessId(businessId), this.ResolveBranchId(branchId));
            return NoContent();
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }
}
