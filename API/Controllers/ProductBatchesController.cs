using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using POSSystem.API.Extensions;
using POSSystem.Application.Medical.Interfaces;

namespace POSSystem.API.Controllers;

[Authorize]
[ApiController]
[Route("api/product-batches")]
public class ProductBatchesController : ControllerBase
{
    private readonly IMedicalBatchService _batchService;

    public ProductBatchesController(IMedicalBatchService batchService)
    {
        _batchService = batchService;
    }

    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] int productId,
        [FromQuery] int? variantId = null,
        [FromQuery] int? warehouseId = null,
        [FromQuery] int? businessId = null,
        [FromQuery] int? branchId = null,
        [FromQuery] bool includeExpired = false)
    {
        if (productId <= 0)
            return BadRequest(new { message = "productId is required." });

        var resolvedBusinessId = this.ResolveBusinessId(businessId);
        var resolvedBranchId = this.ResolveBranchId(branchId);

        if (!await _batchService.IsBatchTrackingEnabledAsync(resolvedBranchId))
            return Ok(Array.Empty<object>());

        var batches = await _batchService.ListAvailableAsync(
            resolvedBusinessId,
            resolvedBranchId,
            productId,
            variantId,
            warehouseId,
            includeExpired);

        return Ok(batches);
    }

    [HttpGet("fifo")]
    public async Task<IActionResult> GetFifo(
        [FromQuery] int productId,
        [FromQuery] int? variantId = null,
        [FromQuery] int? warehouseId = null,
        [FromQuery] int? businessId = null,
        [FromQuery] int? branchId = null)
    {
        if (productId <= 0)
            return BadRequest(new { message = "productId is required." });

        var resolvedBusinessId = this.ResolveBusinessId(businessId);
        var resolvedBranchId = this.ResolveBranchId(branchId);

        var batch = await _batchService.GetFifoBatchAsync(
            resolvedBusinessId, resolvedBranchId, productId, variantId, warehouseId);

        return batch == null ? NotFound() : Ok(batch);
    }
}
