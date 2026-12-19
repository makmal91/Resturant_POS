using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using POSSystem.API.Authorization;
using POSSystem.API.Extensions;
using POSSystem.Application.Common.Constants;
using POSSystem.Application.Kitchen.DTOs;
using POSSystem.Application.Kitchen.Interfaces;
using POSSystem.Domain;

namespace POSSystem.API.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class KitchenController : ControllerBase
{
    private readonly IKitchenOrderService _kitchenOrderService;

    public KitchenController(IKitchenOrderService kitchenOrderService)
    {
        _kitchenOrderService = kitchenOrderService;
    }

    [HttpGet("sections")]
    [RequirePermission(PermissionModules.PosBilling, PermissionActions.View)]
    public async Task<IActionResult> GetSections([FromQuery] int? businessId = null, [FromQuery] int? branchId = null)
    {
        var resolvedBusinessId = this.ResolveBusinessId(businessId);
        var resolvedBranchId = this.ResolveBranchId(branchId);
        var sections = await _kitchenOrderService.GetSectionsAsync(resolvedBusinessId, resolvedBranchId);
        return Ok(sections);
    }

    [HttpGet("board")]
    [RequirePermission(PermissionModules.PosBilling, PermissionActions.View)]
    public async Task<IActionResult> GetBoard([FromQuery] int? businessId = null, [FromQuery] int? branchId = null)
    {
        var resolvedBusinessId = this.ResolveBusinessId(businessId);
        var resolvedBranchId = this.ResolveBranchId(branchId);
        var board = await _kitchenOrderService.GetBoardAsync(resolvedBusinessId, resolvedBranchId);
        return Ok(board);
    }

    [HttpGet("orders")]
    [RequirePermission(PermissionModules.PosBilling, PermissionActions.View)]
    public async Task<IActionResult> GetOrders([FromQuery] int? businessId = null, [FromQuery] int? branchId = null)
        => await GetBoard(businessId, branchId);

    /// <summary>Fire kitchen ticket from POS cart items (kitchen items only).</summary>
    [HttpPost("fire")]
    [RequirePermission(PermissionModules.PosBilling, PermissionActions.Create)]
    public async Task<IActionResult> Fire([FromBody] FireKitchenItemsRequest request)
    {
        if (request.Items == null || request.Items.Count == 0)
            return BadRequest(new { message = "At least one item is required." });

        var resolvedBusinessId = this.ResolveBusinessId(request.BusinessId > 0 ? request.BusinessId : null);
        var resolvedBranchId = this.ResolveBranchId(request.BranchId > 0 ? request.BranchId : null);

        if (resolvedBranchId <= 0)
            return BadRequest(new { message = "BranchId is required." });

        if (!await _kitchenOrderService.IsKitchenEnabledAsync(resolvedBranchId))
            return BadRequest(new { message = "Kitchen Order is disabled." });

        try
        {
            var lines = request.Items.Select(i => (i.ProductId, i.Qty, i.Notes)).ToList();
            KitchenOrder? order;

            if (request.TableOrderId.HasValue && request.TableOrderId.Value > 0)
            {
                order = await _kitchenOrderService.CreateFromTableItemsAsync(
                    request.TableOrderId.Value, resolvedBusinessId, resolvedBranchId, lines);
            }
            else
            {
                order = await _kitchenOrderService.CreateFromPosItemsAsync(
                    resolvedBusinessId, resolvedBranchId, lines);
            }

            if (order == null)
                return Ok(new { fired = false, message = "No kitchen items to send." });

            var kot = await _kitchenOrderService.GetKotAsync(order.Id, resolvedBusinessId, resolvedBranchId);
            return Ok(new
            {
                fired = true,
                kitchenOrderId = order.Id,
                ticketNo = order.TicketNo,
                kotPrintEnabled = await _kitchenOrderService.IsKotPrintEnabledAsync(resolvedBranchId),
                kot
            });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPut("items/{itemId:int}/status")]
    [RequirePermission(PermissionModules.PosBilling, PermissionActions.Edit)]
    public async Task<IActionResult> UpdateItemStatus(
        int itemId,
        [FromBody] UpdateKitchenStatusRequest request,
        [FromQuery] int? businessId = null,
        [FromQuery] int? branchId = null)
    {
        if (!TryParseStatus(request.Status, out var status))
            return BadRequest(new { message = "Status must be Pending, Preparing, or Ready." });

        try
        {
            var resolvedBusinessId = this.ResolveBusinessId(businessId);
            var resolvedBranchId = this.ResolveBranchId(branchId);
            var item = await _kitchenOrderService.UpdateItemStatusAsync(
                itemId, status, resolvedBusinessId, resolvedBranchId);
            return Ok(item);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPut("orders/{kitchenOrderId:int}/status")]
    [RequirePermission(PermissionModules.PosBilling, PermissionActions.Edit)]
    public async Task<IActionResult> UpdateOrderStatus(
        int kitchenOrderId,
        [FromBody] UpdateKitchenStatusRequest request,
        [FromQuery] int? businessId = null,
        [FromQuery] int? branchId = null)
    {
        if (!TryParseStatus(request.Status, out var status))
            return BadRequest(new { message = "Status must be Pending, Preparing, or Ready." });

        try
        {
            var resolvedBusinessId = this.ResolveBusinessId(businessId);
            var resolvedBranchId = this.ResolveBranchId(branchId);
            await _kitchenOrderService.UpdateOrderStatusAsync(
                kitchenOrderId, status, resolvedBusinessId, resolvedBranchId);
            return Ok(new { success = true });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("kot/{kitchenOrderId:int}")]
    [RequirePermission(PermissionModules.PosBilling, PermissionActions.View)]
    public async Task<IActionResult> GetKot(
        int kitchenOrderId,
        [FromQuery] int? businessId = null,
        [FromQuery] int? branchId = null)
    {
        var resolvedBusinessId = this.ResolveBusinessId(businessId);
        var resolvedBranchId = this.ResolveBranchId(branchId);
        var kot = await _kitchenOrderService.GetKotAsync(kitchenOrderId, resolvedBusinessId, resolvedBranchId);
        return kot == null ? NotFound(new { message = "Kitchen order not found." }) : Ok(kot);
    }

    [HttpGet("kot/by-sale/{saleInvoiceId:int}")]
    [RequirePermission(PermissionModules.PosBilling, PermissionActions.View)]
    public async Task<IActionResult> GetKotBySale(
        int saleInvoiceId,
        [FromQuery] int? businessId = null,
        [FromQuery] int? branchId = null)
    {
        var resolvedBusinessId = this.ResolveBusinessId(businessId);
        var resolvedBranchId = this.ResolveBranchId(branchId);
        var kot = await _kitchenOrderService.GetKotBySaleAsync(saleInvoiceId, resolvedBusinessId, resolvedBranchId);
        return kot == null ? NotFound(new { message = "No kitchen ticket for this sale." }) : Ok(kot);
    }

    private static bool TryParseStatus(string? value, out KitchenOrderStatus status)
    {
        status = KitchenOrderStatus.Pending;
        if (string.IsNullOrWhiteSpace(value)) return false;
        return Enum.TryParse(value.Trim(), ignoreCase: true, out status)
               && Enum.IsDefined(typeof(KitchenOrderStatus), status);
    }
}
