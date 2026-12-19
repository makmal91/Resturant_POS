using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using POSSystem.API.Authorization;
using POSSystem.API.Extensions;
using POSSystem.Application.Common.Constants;
using POSSystem.Application.Tables.DTOs;
using POSSystem.Application.Tables.Interfaces;

namespace POSSystem.API.Controllers;

[Authorize]
[ApiController]
[Route("api/tables")]
public class TablesController : ControllerBase
{
    private readonly ITableManagementService _service;

    public TablesController(ITableManagementService service)
    {
        _service = service;
    }

    [HttpGet("floor")]
    [RequirePermission(PermissionModules.PosBilling, PermissionActions.View)]
    public async Task<IActionResult> GetFloor([FromQuery] int? businessId = null, [FromQuery] int? branchId = null)
    {
        try
        {
            var floor = await _service.GetFloorAsync(
                this.ResolveBusinessId(businessId),
                this.ResolveBranchId(branchId));
            return Ok(floor);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost]
    [RequirePermission(PermissionModules.PosBilling, PermissionActions.Create)]
    public async Task<IActionResult> Create([FromBody] CreateTableDto dto)
    {
        try
        {
            dto.BusinessId = this.ResolveBusinessId(dto.BusinessId > 0 ? dto.BusinessId : null);
            dto.BranchId = this.ResolveBranchId(dto.BranchId > 0 ? dto.BranchId : null);
            var table = await _service.CreateTableAsync(dto);
            return Ok(table);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPut("{tableId:int}")]
    [RequirePermission(PermissionModules.PosBilling, PermissionActions.Edit)]
    public async Task<IActionResult> Update(int tableId, [FromBody] UpdateTableDto dto, [FromQuery] int? businessId = null, [FromQuery] int? branchId = null)
    {
        try
        {
            var table = await _service.UpdateTableAsync(
                tableId, dto, this.ResolveBusinessId(businessId), this.ResolveBranchId(branchId));
            return Ok(table);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpDelete("{tableId:int}")]
    [RequirePermission(PermissionModules.PosBilling, PermissionActions.Delete)]
    public async Task<IActionResult> Delete(int tableId, [FromQuery] int? businessId = null, [FromQuery] int? branchId = null)
    {
        try
        {
            await _service.DeleteTableAsync(tableId, this.ResolveBusinessId(businessId), this.ResolveBranchId(branchId));
            return Ok(new { message = "Table deleted." });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("{tableId:int}/open")]
    [RequirePermission(PermissionModules.PosBilling, PermissionActions.Create)]
    public async Task<IActionResult> Open(int tableId, [FromBody] OpenTableRequest? request, [FromQuery] int? businessId = null, [FromQuery] int? branchId = null)
    {
        try
        {
            var order = await _service.OpenTableAsync(
                tableId, request ?? new OpenTableRequest(),
                this.ResolveBusinessId(businessId), this.ResolveBranchId(branchId));
            return Ok(order);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("{tableId:int}/order")]
    [RequirePermission(PermissionModules.PosBilling, PermissionActions.View)]
    public async Task<IActionResult> GetActiveOrder(int tableId, [FromQuery] int? businessId = null, [FromQuery] int? branchId = null)
    {
        try
        {
            var order = await _service.GetActiveOrderAsync(
                tableId, this.ResolveBusinessId(businessId), this.ResolveBranchId(branchId));
            return Ok(order);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("orders/{orderId:int}/items")]
    [RequirePermission(PermissionModules.PosBilling, PermissionActions.Edit)]
    public async Task<IActionResult> AddItems(int orderId, [FromBody] List<AddTableOrderItemRequest> items, [FromQuery] int? businessId = null, [FromQuery] int? branchId = null)
    {
        try
        {
            var order = await _service.AddItemsAsync(
                orderId, items, this.ResolveBusinessId(businessId), this.ResolveBranchId(branchId));
            return Ok(order);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("orders/{orderId:int}/hold")]
    [RequirePermission(PermissionModules.PosBilling, PermissionActions.Edit)]
    public async Task<IActionResult> Hold(int orderId, [FromQuery] int? businessId = null, [FromQuery] int? branchId = null)
    {
        try
        {
            return Ok(await _service.HoldOrderAsync(orderId, this.ResolveBusinessId(businessId), this.ResolveBranchId(branchId)));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("orders/{orderId:int}/resume")]
    [RequirePermission(PermissionModules.PosBilling, PermissionActions.Edit)]
    public async Task<IActionResult> Resume(int orderId, [FromQuery] int? businessId = null, [FromQuery] int? branchId = null)
    {
        try
        {
            return Ok(await _service.ResumeOrderAsync(orderId, this.ResolveBusinessId(businessId), this.ResolveBranchId(branchId)));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("orders/{orderId:int}/close")]
    [RequirePermission(PermissionModules.PosBilling, PermissionActions.Edit)]
    public async Task<IActionResult> Close(int orderId, [FromQuery] int? businessId = null, [FromQuery] int? branchId = null)
    {
        try
        {
            return Ok(await _service.CloseOrderAsync(orderId, this.ResolveBusinessId(businessId), this.ResolveBranchId(branchId)));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("orders/{orderId:int}/transfer")]
    [RequirePermission(PermissionModules.PosBilling, PermissionActions.Edit)]
    public async Task<IActionResult> Transfer(int orderId, [FromBody] TransferTableRequest request, [FromQuery] int? businessId = null, [FromQuery] int? branchId = null)
    {
        try
        {
            return Ok(await _service.TransferTableAsync(orderId, request, this.ResolveBusinessId(businessId), this.ResolveBranchId(branchId)));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("merge")]
    [RequirePermission(PermissionModules.PosBilling, PermissionActions.Edit)]
    public async Task<IActionResult> Merge([FromBody] MergeTablesRequest request, [FromQuery] int? businessId = null, [FromQuery] int? branchId = null)
    {
        try
        {
            return Ok(await _service.MergeTablesAsync(request, this.ResolveBusinessId(businessId), this.ResolveBranchId(branchId)));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("orders/{orderId:int}/split")]
    [RequirePermission(PermissionModules.PosBilling, PermissionActions.Edit)]
    public async Task<IActionResult> Split(int orderId, [FromBody] SplitBillRequest request, [FromQuery] int? businessId = null, [FromQuery] int? branchId = null)
    {
        try
        {
            return Ok(await _service.SplitBillAsync(orderId, request, this.ResolveBusinessId(businessId), this.ResolveBranchId(branchId)));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("{tableId:int}/reserve")]
    [RequirePermission(PermissionModules.PosBilling, PermissionActions.Edit)]
    public async Task<IActionResult> Reserve(int tableId, [FromBody] ReserveTableRequest? request, [FromQuery] int? businessId = null, [FromQuery] int? branchId = null)
    {
        try
        {
            await _service.ReserveTableAsync(
                tableId, request ?? new ReserveTableRequest(),
                this.ResolveBusinessId(businessId), this.ResolveBranchId(branchId));
            return Ok(new { message = "Table reserved." });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("{tableId:int}/unreserve")]
    [RequirePermission(PermissionModules.PosBilling, PermissionActions.Edit)]
    public async Task<IActionResult> Unreserve(int tableId, [FromQuery] int? businessId = null, [FromQuery] int? branchId = null)
    {
        try
        {
            await _service.UnreserveTableAsync(tableId, this.ResolveBusinessId(businessId), this.ResolveBranchId(branchId));
            return Ok(new { message = "Reservation cleared." });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }
}
