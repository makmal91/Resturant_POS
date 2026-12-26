using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using POSSystem.Application.Ai;
using POSSystem.API.Extensions;
using POSSystem.Application.Ai.DTOs;
using POSSystem.Application.Ai.Interfaces;
using POSSystem.Application.Common.DTOs;
using POSSystem.Domain;

namespace POSSystem.API.Controllers;

/// <summary>
/// AI Assistant. This controller is not in <c>ApiPermissionMapper</c>, so every action
/// must enforce its own access rule.
/// </summary>
[Authorize]
[ApiController]
[Route("api/ai")]
public sealed class AiController : ControllerBase
{
    private readonly IAiSettingsService _settingsService;
    private readonly IAiUsageService _usageService;
    private readonly IAiFunctionService _functionService;
    private readonly IAiChatService _chatService;

    public AiController(IAiSettingsService settingsService, IAiUsageService usageService, IAiFunctionService functionService,
        IAiChatService chatService)
    {
        _chatService = chatService;
        _functionService = functionService;
        _settingsService = settingsService;
        _usageService = usageService;
    }

    /// <summary>Availability and question counts only; no cost, key or settings values.</summary>
    [HttpGet("status")]
    public async Task<IActionResult> GetStatus(CancellationToken cancellationToken)
    {
        // Permission first: without a license this must not touch the AI tables.
        var canUse = await _functionService.CanUseAssistantAsync(Caller());
        var status = canUse ? await _usageService.GetStatusAsync(cancellationToken) : new AiStatusDto();
        status.CanUse = canUse;
        return Ok(status);
    }

    [HttpGet("usage")]
    public async Task<IActionResult> GetUsage([FromQuery] PagedListQueryDto query, CancellationToken cancellationToken)
    {
        if (!IsSystemAdmin())
            return Forbidden("Only System Admin can view AI usage.");

        return Ok(await _usageService.GetUsageAsync(query, cancellationToken));
    }

    [HttpGet("settings")]
    public async Task<IActionResult> GetSettings(CancellationToken cancellationToken)
    {
        if (!IsSystemAdmin())
            return Forbidden("Only System Admin can view AI settings.");

        return Ok(await _settingsService.GetAsync(cancellationToken));
    }

    [HttpPut("settings")]
    public async Task<IActionResult> UpdateSettings([FromBody] UpdateAiSettingsDto dto, CancellationToken cancellationToken)
    {
        if (!IsSystemAdmin())
            return Forbidden("Only System Admin can change AI settings.");

        try
        {
            return Ok(await _settingsService.UpdateAsync(dto, cancellationToken));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Forbidden(ex.Message);
        }
    }

    /// <summary>
    /// A typed question. Limits and provider failures return 200 with <c>succeeded: false</c> and a message;
    /// the provider's own status code is never passed on (a 401 would sign the user out).
    /// </summary>
    [HttpPost("ask")]
    public async Task<IActionResult> Ask([FromBody] AskAiDto dto, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(dto.Question))
            return BadRequest(new { message = "Question is required." });

        var answer = await _chatService.AskAsync(dto.Question, dto.History, Caller(), cancellationToken);
        return answer.Code == AiNotices.NotAllowed.Code
            ? StatusCode(StatusCodes.Status403Forbidden, answer)
            : Ok(answer);
    }

    /// <summary>The preset questions this user may ask. They read data directly and never call the AI.</summary>
    [HttpGet("functions")]
    public async Task<IActionResult> GetFunctions(CancellationToken cancellationToken) =>
        Ok(await _functionService.ListAsync(Caller(), cancellationToken));

    [HttpPost("functions/{name}")]
    public async Task<IActionResult> RunFunction(string name, [FromBody] RunAiFunctionDto? dto, CancellationToken cancellationToken)
    {
        var result = await _functionService.RunAsync(name, dto?.Arguments, Caller(), cancellationToken);
        return result.Status switch
        {
            AiFunctionStatus.NotFound => NotFound(result),
            AiFunctionStatus.Forbidden => StatusCode(StatusCodes.Status403Forbidden, result),
            AiFunctionStatus.BadRequest => BadRequest(result),
            _ => Ok(result)
        };
    }

    /// <summary>Built only from the token and the branch header that BranchAccessMiddleware validated.</summary>
    private AiCaller Caller() => new(
        this.ResolveUserId() ?? 0,
        this.ResolveBusinessId(),
        this.ResolveBranchId(),
        int.TryParse(User.FindFirstValue("roleId"), out var roleId) ? roleId : 0,
        User.FindFirstValue(ClaimTypes.Role) ?? string.Empty);

    private ObjectResult Forbidden(string message) =>
        StatusCode(StatusCodes.Status403Forbidden, new { message });

    private bool IsSystemAdmin() =>
        RoleNames.IsMasterUser(User.FindFirstValue(ClaimTypes.Role) ?? string.Empty);
}
