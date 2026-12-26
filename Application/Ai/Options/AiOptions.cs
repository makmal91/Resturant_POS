namespace POSSystem.Application.Ai.Options;

/// <summary>Bound from the "Ai" configuration section.</summary>
public sealed class AiOptions
{
    public const string SectionName = "Ai";

    /// <summary>Folder for the keys that encrypt the API key. Empty means the per-machine data folder.</summary>
    public string KeyDirectory { get; set; } = string.Empty;

    /// <summary>Provider address. Empty means the official OpenAI API.</summary>
    public string BaseUrl { get; set; } = string.Empty;

    /// <summary>none, low, medium, high, xhigh or max. Reasoning tokens count against the output limit.</summary>
    public string ReasoningEffort { get; set; } = "low";

    /// <summary>How many times one question may call functions before the model must answer.</summary>
    public int MaxToolRounds { get; set; } = 3;

    /// <summary>Longest wait for one provider call.</summary>
    public int TimeoutSeconds { get; set; } = 60;

    /// <summary>How many earlier questions are sent along with a new one; 0 turns follow-ups off.</summary>
    public int MaxHistoryTurns { get; set; } = 6;

    /// <summary>Most characters of earlier conversation sent with a question.</summary>
    public int MaxHistoryChars { get; set; } = 6000;

    /// <summary>Values used until a System Admin saves the settings. AI always starts disabled.</summary>
    public AiDefaultOptions Defaults { get; set; } = new();

    /// <summary>The vendor's help contacts shown under the chat; empty values are left out.</summary>
    public AiSupportOptions Support { get; set; } = new();
}

public sealed class AiSupportOptions
{
    public string Website { get; set; } = string.Empty;
    public string[] Phones { get; set; } = Array.Empty<string>();
}

public sealed class AiDefaultOptions
{
    public string Model { get; set; } = "gpt-6-luna";
    public int MonthlyQuestionLimit { get; set; } = 2000;
    public int DailyLimit { get; set; } = 150;
    public decimal MonthlyCostLimitUsd { get; set; } = 1.50m;
    public int MaxInputTokens { get; set; } = 24000;
    public int MaxOutputTokens { get; set; } = 2000;
    public int WarningPercent { get; set; } = 80;
    public decimal InputPricePerMillionUsd { get; set; } = 0.10m;
    public decimal OutputPricePerMillionUsd { get; set; } = 0.50m;

    /// <summary>0 means not set; costs are then shown in USD only.</summary>
    public decimal UsdPkrRate { get; set; }

    public string TimeZoneId { get; set; } = "Asia/Karachi";
}
