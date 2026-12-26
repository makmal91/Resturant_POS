using System.Text.Json.Serialization;

namespace POSSystem.Application.Ai.DTOs;

public sealed record AiFunctionParameter(string Name, string Description, bool Required);

public sealed class AiFunctionInfoDto
{
    public string Name { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public string LabelRomanUrdu { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public IReadOnlyList<AiFunctionParameter> Parameters { get; set; } = Array.Empty<AiFunctionParameter>();
}

public sealed class AskAiDto
{
    public string? Question { get; set; }

    /// <summary>Earlier turns of this chat, oldest first, so that follow-up questions make sense. Never stored.</summary>
    public List<AiChatTurnDto>? History { get; set; }
}

public sealed class AiChatTurnDto
{
    public string? Question { get; set; }
    public string? Answer { get; set; }
    /// <summary>The figures shown for that question, as JSON.</summary>
    public string? Data { get; set; }
}

/// <summary>A function result behind an answer, so the chat can show it as a card.</summary>
public sealed record AiAnswerResultDto(string Name, AiFunctionResult Result);

public sealed class RunAiFunctionDto
{
    public Dictionary<string, string>? Arguments { get; set; }
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum AiFunctionStatus
{
    Ok,
    /// <summary>No data to show; the message says why (for example, several customers match).</summary>
    NeedsInput,
    Unavailable,
    BadRequest,
    Forbidden,
    NotFound
}

public sealed class AiFunctionResult
{
    public AiFunctionStatus Status { get; set; }
    public object? Data { get; set; }
    public string? Message { get; set; }
    public string? MessageRomanUrdu { get; set; }

    public static AiFunctionResult Ok(object data) => new() { Status = AiFunctionStatus.Ok, Data = data };

    public static AiFunctionResult Fail(AiFunctionStatus status, string message, string romanUrdu, object? data = null) =>
        new() { Status = status, Message = message, MessageRomanUrdu = romanUrdu, Data = data };
}
