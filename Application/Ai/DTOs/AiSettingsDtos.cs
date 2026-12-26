using System.ComponentModel.DataAnnotations;

namespace POSSystem.Application.Ai.DTOs;

/// <summary>What the settings screen receives. The API key itself is never included.</summary>
public sealed class AiSettingsDto
{
    public bool LicenseAllowsAi { get; set; }
    public bool IsEnabled { get; set; }
    public string Model { get; set; } = string.Empty;
    public bool HasApiKey { get; set; }
    /// <summary>A key is stored but cannot be decrypted on this server, so it must be entered again.</summary>
    public bool ApiKeyUnreadable { get; set; }
    public DateTime? ApiKeyUpdatedAt { get; set; }
    public int MonthlyQuestionLimit { get; set; }
    public int DailyLimit { get; set; }
    public decimal MonthlyCostLimitUsd { get; set; }
    public int MaxInputTokens { get; set; }
    public int MaxOutputTokens { get; set; }
    public int WarningPercent { get; set; }
    public decimal InputPricePerMillionUsd { get; set; }
    public decimal OutputPricePerMillionUsd { get; set; }
    public decimal UsdPkrRate { get; set; }
    public string TimeZoneId { get; set; } = string.Empty;
}

/// <summary>
/// Full replacement of the settings. Fields are nullable so that a missing one is rejected
/// instead of silently saving zero.
/// </summary>
public sealed class UpdateAiSettingsDto
{
    [Required] public bool? IsEnabled { get; set; }
    [Required, StringLength(100)] public string? Model { get; set; }

    /// <summary>New API key. Leave empty to keep the stored one.</summary>
    [StringLength(500)] public string? ApiKey { get; set; }
    public bool ClearApiKey { get; set; }

    [Required, Range(0, 1_000_000)] public int? MonthlyQuestionLimit { get; set; }
    [Required, Range(0, 100_000)] public int? DailyLimit { get; set; }
    [Required, Range(0, 100_000)] public decimal? MonthlyCostLimitUsd { get; set; }
    [Required, Range(1, 1_000_000)] public int? MaxInputTokens { get; set; }
    [Required, Range(1, 128_000)] public int? MaxOutputTokens { get; set; }
    [Required, Range(1, 100)] public int? WarningPercent { get; set; }
    [Required, Range(0, 10_000)] public decimal? InputPricePerMillionUsd { get; set; }
    [Required, Range(0, 10_000)] public decimal? OutputPricePerMillionUsd { get; set; }
    [Required, Range(0, 100_000)] public decimal? UsdPkrRate { get; set; }
    [Required, StringLength(100)] public string? TimeZoneId { get; set; }
}
