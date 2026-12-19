using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using POSSystem.Application.ModuleSettings.DTOs;
using POSSystem.Application.ModuleSettings.Interfaces;
using POSSystem.Domain;

namespace POSSystem.API.Controllers;

[Authorize]
[ApiController]
[Route("api/modulesettings")]
public class ModuleSettingsController : ControllerBase
{
    private readonly IModuleSettingService _moduleSettingService;

    public ModuleSettingsController(IModuleSettingService moduleSettingService)
    {
        _moduleSettingService = moduleSettingService;
    }

    [HttpGet("{moduleKey}")]
    public async Task<IActionResult> GetAll(string moduleKey, [FromQuery] int? branchId = null)
    {
        var settings = await _moduleSettingService.GetAll(moduleKey, NormalizeBranchId(branchId));
        return Ok(settings);
    }

    [HttpPost("update")]
    public async Task<IActionResult> Update([FromBody] UpdateModuleSettingRequest request)
    {
        if (!IsSystemAdmin())
            return StatusCode(StatusCodes.Status403Forbidden, new { message = "Only System Admin can update module settings." });

        if (request == null ||
            string.IsNullOrWhiteSpace(request.ModuleKey) ||
            string.IsNullOrWhiteSpace(request.SettingKey))
        {
            return BadRequest(new { message = "moduleKey and settingKey are required." });
        }

        try
        {
            await _moduleSettingService.Set(
                request.ModuleKey.Trim(),
                request.SettingKey.Trim(),
                request.Value ?? string.Empty,
                NormalizeBranchId(request.BranchId));

            return Ok(new { message = "Setting updated successfully." });
        }
        catch (InvalidOperationException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    private static int? NormalizeBranchId(int? branchId) =>
        branchId.HasValue && branchId.Value > 0 ? branchId : null;

    private bool IsSystemAdmin()
    {
        var role = User.FindFirst(ClaimTypes.Role)?.Value;
        return RoleNames.IsMasterUser(role ?? string.Empty);
    }
}
