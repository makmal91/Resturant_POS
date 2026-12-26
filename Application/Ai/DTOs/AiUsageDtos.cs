using POSSystem.Application.Common.DTOs;

namespace POSSystem.Application.Ai.DTOs;

/// <summary>Who is asking. Always built from the authenticated request, never from the request body.</summary>
/// <param name="BranchId">The active branch; 0 means all branches.</param>
public sealed record AiCaller(int UserId, int BusinessId, int BranchId, int RoleId, string RoleName);

public sealed class AiStatusDto
{
    /// <summary>The license includes AI and this user may use it; when false the UI hides the assistant.</summary>
    public bool CanUse { get; set; }
    public bool IsAvailable { get; set; }
    /// <summary>Why the assistant is unavailable; null when it is available.</summary>
    public string? Code { get; set; }
    public string? Message { get; set; }
    public string? MessageRomanUrdu { get; set; }
    /// <summary>A limit has reached the configured warning percentage.</summary>
    public bool IsWarning { get; set; }
    public int MonthlyUsed { get; set; }
    public int MonthlyLimit { get; set; }
    public int DailyUsed { get; set; }
    public int DailyLimit { get; set; }
    public string? SupportWebsite { get; set; }
    public IReadOnlyList<string> SupportPhones { get; set; } = Array.Empty<string>();
}

public sealed class AiUsageRowDto
{
    public int Id { get; set; }
    /// <summary>UTC.</summary>
    public DateTime CreatedAt { get; set; }
    public int UserId { get; set; }
    public string UserName { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public int InputTokens { get; set; }
    public int OutputTokens { get; set; }
    public decimal CostUsd { get; set; }
    public decimal? CostPkr { get; set; }
    public string Status { get; set; } = string.Empty;
}

public sealed class AiUsagePageDto : PagedResultDto<AiUsageRowDto>
{
    public int MonthlyQuestions { get; set; }
    public int MonthlyQuestionLimit { get; set; }
    public decimal MonthlyCostUsd { get; set; }
    public decimal MonthlyCostLimitUsd { get; set; }
    public decimal? MonthlyCostPkr { get; set; }
}

public sealed class AiAnswerDto
{
    public bool Succeeded { get; set; }
    public string? Answer { get; set; }
    public IReadOnlyList<AiAnswerResultDto> Results { get; set; } = Array.Empty<AiAnswerResultDto>();
    public string? Code { get; set; }
    public string? Message { get; set; }
    public string? MessageRomanUrdu { get; set; }
}
