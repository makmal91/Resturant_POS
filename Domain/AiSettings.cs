namespace POSSystem.Domain;

/// <summary>
/// AI Assistant configuration. One row per client database (not per branch),
/// so it deliberately does not derive from <see cref="BaseEntity"/>.
/// </summary>
public class AiSettings
{
    public int Id { get; set; }

    public bool IsEnabled { get; set; }
    public string Model { get; set; } = string.Empty;

    /// <summary>Provider API key, encrypted. Never returned to clients.</summary>
    public string? ApiKeyProtected { get; set; }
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

    /// <summary>Time zone in which daily and monthly limits reset.</summary>
    public string TimeZoneId { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }
    public int CreatedBy { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public int? UpdatedBy { get; set; }
}
