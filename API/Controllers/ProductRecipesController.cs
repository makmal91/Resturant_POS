using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using POSSystem.API.Authorization;
using POSSystem.API.Extensions;
using POSSystem.Application.Common.Constants;
using POSSystem.Application.ProductRecipes.DTOs;
using POSSystem.Application.ProductRecipes.Interfaces;

namespace POSSystem.API.Controllers;

[Authorize]
[ApiController]
[Route("api/product-recipes")]
public class ProductRecipesController : ControllerBase
{
    private readonly IProductRecipeService _recipes;

    public ProductRecipesController(IProductRecipeService recipes) => _recipes = recipes;

    [HttpGet("product-types")]
    [RequirePermission(PermissionModules.Products, PermissionActions.View)]
    public async Task<IActionResult> GetProductTypes()
        => Ok(await _recipes.GetProductTypesAsync());

    [HttpGet("by-product/{productId:int}")]
    [RequirePermission(PermissionModules.Products, PermissionActions.View)]
    public async Task<IActionResult> GetByProduct(
        int productId, [FromQuery] int? businessId = null, [FromQuery] int? branchId = null)
    {
        var bid = this.ResolveBusinessId(businessId);
        var brid = this.ResolveBranchId(branchId);
        var recipe = await _recipes.GetByProductIdAsync(productId, bid, brid);
        return recipe == null ? NotFound(new { message = "No active recipe for this product." }) : Ok(recipe);
    }

    [HttpGet]
    [RequirePermission(PermissionModules.Products, PermissionActions.View)]
    public async Task<IActionResult> GetPaged(
        [FromQuery] POSSystem.Application.Common.DTOs.PagedListQueryDto query,
        [FromQuery] int? businessId = null, [FromQuery] int? branchId = null)
        => Ok(await _recipes.GetPagedAsync(this.ResolveBusinessId(businessId), this.ResolveBranchId(branchId), query));

    [HttpGet("raw-materials")]
    [RequirePermission(PermissionModules.Products, PermissionActions.View)]
    public async Task<IActionResult> GetRawMaterials(
        [FromQuery] int? businessId = null, [FromQuery] int? branchId = null)
        => Ok(await _recipes.GetRawMaterialsAsync(this.ResolveBusinessId(businessId), this.ResolveBranchId(branchId)));

    [HttpGet("{id:int}")]
    [RequirePermission(PermissionModules.Products, PermissionActions.View)]
    public async Task<IActionResult> GetById(
        int id, [FromQuery] int? businessId = null, [FromQuery] int? branchId = null)
    {
        var recipe = await _recipes.GetByIdAsync(id, this.ResolveBusinessId(businessId), this.ResolveBranchId(branchId));
        return recipe == null ? NotFound(new { message = "Recipe not found." }) : Ok(recipe);
    }

    [HttpPost]
    [RequirePermission(PermissionModules.Products, PermissionActions.Create)]
    public async Task<IActionResult> Create([FromBody] CreateProductRecipeDto dto)
    {
        try
        {
            dto.BusinessId = this.ResolveBusinessId(dto.BusinessId > 0 ? dto.BusinessId : null);
            dto.BranchId = this.ResolveBranchId(dto.BranchId > 0 ? dto.BranchId : null);
            var created = await _recipes.CreateAsync(dto);
            return Ok(created);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPut("{id:int}")]
    [RequirePermission(PermissionModules.Products, PermissionActions.Edit)]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateProductRecipeDto dto)
    {
        try
        {
            dto.BusinessId = this.ResolveBusinessId(dto.BusinessId > 0 ? dto.BusinessId : null);
            dto.BranchId = this.ResolveBranchId(dto.BranchId > 0 ? dto.BranchId : null);
            return Ok(await _recipes.UpdateAsync(id, dto));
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
            await _recipes.DeleteAsync(id, this.ResolveBusinessId(businessId), this.ResolveBranchId(branchId));
            return NoContent();
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }
}
