using POSSystem.Application.Ai.DTOs;

namespace POSSystem.Application.Ai.Interfaces;

/// <summary>Runs one function and returns its result as JSON. Permissions are checked inside.</summary>
public delegate Task<string> AiToolRunner(string name, IReadOnlyDictionary<string, string> arguments, CancellationToken cancellationToken);

/// <summary>An earlier question and what was answered.</summary>
public sealed record AiTurn(string Question, string Answer);

public sealed record AiProviderRequest(
    string ApiKey,
    string Model,
    string Question,
    int MaxInputTokens,
    int MaxOutputTokens,
    IReadOnlyList<AiFunctionInfoDto> Tools,
    AiToolRunner RunTool,
    IReadOnlyList<AiTurn> History);

public sealed record AiProviderResult(string Answer, int InputTokens, int OutputTokens);

/// <summary>
/// The provider call failed in a known way. The token counts are what the provider billed
/// before failing (zero when the request was never accepted).
/// </summary>
public sealed class AiProviderException : Exception
{
    public int InputTokens { get; }
    public int OutputTokens { get; }

    /// <summary>What to tell the user; null means the service is unavailable.</summary>
    public AiNotice? Notice { get; }

    public AiProviderException(string message, int inputTokens = 0, int outputTokens = 0, Exception? inner = null, AiNotice? notice = null)
        : base(message, inner)
    {
        Notice = notice;
        InputTokens = inputTokens;
        OutputTokens = outputTokens;
    }
}

public interface IAiChatProvider
{
    /// <summary>The token maximums apply to the whole question, including every tool round.</summary>
    Task<AiProviderResult> AskAsync(AiProviderRequest request, CancellationToken cancellationToken = default);
}
