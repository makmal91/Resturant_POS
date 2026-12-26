using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using POSSystem.API.Extensions;
using POSSystem.Application.Returns;
using POSSystem.Domain;

namespace POSSystem.API.Controllers;

/// <summary>Sale and purchase returns share these endpoints; the route decides the module permission.</summary>
public abstract class ReturnsControllerBase : ControllerBase
{
    private readonly IReturnService _returns;

    protected ReturnsControllerBase(IReturnService returns) => _returns = returns;

    protected abstract ReturnType Type { get; }

    [HttpGet]
    public async Task<IActionResult> GetPaged([FromQuery] ReturnListQueryDto query, [FromQuery] int? branchId) =>
        Ok(await _returns.GetPagedAsync(
            Type, this.ResolveBusinessId(), this.ResolveBranchId(branchId), query));

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id, [FromQuery] int? branchId)
    {
        var note = await _returns.GetByIdAsync(Type, id, this.ResolveBusinessId(), this.ResolveBranchId(branchId));
        return note == null ? NotFound() : Ok(note);
    }

    [HttpGet("invoices")]
    public async Task<IActionResult> SearchInvoices([FromQuery] string? search, [FromQuery] int? branchId) =>
        Ok(await _returns.SearchSourcesAsync(
            Type, this.ResolveBusinessId(), this.ResolveBranchId(branchId), search));

    [HttpGet("invoices/{sourceId:int}")]
    public async Task<IActionResult> GetInvoice(int sourceId, [FromQuery] int? branchId)
    {
        try
        {
            return Ok(await _returns.GetSourceAsync(
                Type, sourceId, this.ResolveBusinessId(), this.ResolveBranchId(branchId)));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateReturnDto dto)
    {
        dto.BusinessId = this.ResolveBusinessId(dto.BusinessId > 0 ? dto.BusinessId : null);
        dto.BranchId = this.ResolveBranchId(dto.BranchId > 0 ? dto.BranchId : null);
        dto.CreatedByName = User.FindFirstValue(ClaimTypes.Name);

        try
        {
            return Ok(await _returns.CreateAsync(Type, dto));
        }
        catch (InvalidOperationException ex)
        {
            await HttpContextExceptionLogging.LogAsync(HttpContext, ex);
            return BadRequest(new { message = ex.Message });
        }
    }
}
