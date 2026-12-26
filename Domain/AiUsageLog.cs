namespace POSSystem.Domain;

/// <summary>One AI question: who asked, when, and what it cost. Question and answer text is not stored.</summary>
public class AiUsageLog : BaseEntity
{
    public int UserId { get; set; }
    public string Model { get; set; } = string.Empty;
    public int InputTokens { get; set; }
    public int OutputTokens { get; set; }
    public decimal CostUsd { get; set; }
    public AiUsageStatus Status { get; set; }
}

public enum AiUsageStatus
{
    /// <summary>Worst-case cost held while the provider call is running.</summary>
    Reserved = 0,
    Completed = 1,
    Failed = 2
}
