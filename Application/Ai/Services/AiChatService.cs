using POSSystem.Application.Ai.Options;
using Microsoft.Extensions.Options;
using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using POSSystem.Application.Ai.DTOs;
using POSSystem.Application.Ai.Interfaces;

namespace POSSystem.Application.Ai.Services;

/// <summary>
/// Check the user, reserve, call the provider, settle. The question and answer are not stored or logged.
/// </summary>
public sealed class AiChatService : IAiChatService
{
    private readonly AiOptions _options;
    private static readonly JsonSerializerOptions ToolJson = new(JsonSerializerDefaults.Web)
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping // keeps Urdu names short and readable
    };

    private readonly IAiFunctionService _functions;
    private readonly IAiUsageService _usage;
    private readonly IAiChatProvider _provider;
    private readonly ILogger<AiChatService> _logger;

    public AiChatService(
        IAiFunctionService functions, IAiUsageService usage, IAiChatProvider provider, ILogger<AiChatService> logger,
        IOptions<AiOptions> options)
    {
        _options = options.Value;
        _functions = functions;
        _usage = usage;
        _provider = provider;
        _logger = logger;
    }

    public async Task<AiAnswerDto> AskAsync(
        string question, IReadOnlyList<AiChatTurnDto>? history, AiCaller caller, CancellationToken cancellationToken = default)
    {
        question = question?.Trim() ?? string.Empty;
        if (question.Length == 0)
            throw new ArgumentException("Question is required.", nameof(question));

        if (!await _functions.CanUseAssistantAsync(caller))
            return Failure(AiNotices.NotAllowed);

        // The model is offered only what this user may see, and RunAsync checks again on every call.
        var tools = await _functions.ListAsync(caller, cancellationToken);

        var turns = Trim(history);
        // What was shown to the user, one entry for each different call.
        var shown = new Dictionary<string, AiAnswerResultDto>();

        AiReservation reservation;
        try
        {
            // Rough size check only; the provider enforces the real token maximums.
            reservation = await _usage.ReserveAsync(
                caller, (question.Length + turns.Sum(t => t.Question.Length + t.Answer.Length)) / 4, cancellationToken);
        }
        catch (AiBlockedException ex)
        {
            return Failure(ex.Notice);
        }

        AiProviderResult result;
        try
        {
            result = await _provider.AskAsync(
                new AiProviderRequest(reservation.ApiKey, reservation.Model, question,
                    reservation.MaxInputTokens, reservation.MaxOutputTokens, tools,
                    async (name, arguments, token) =>
                    {
                        var run = await _functions.RunAsync(name, arguments, caller, token);
                        if (run.Status is AiFunctionStatus.Ok or AiFunctionStatus.NeedsInput)
                            shown[name + JsonSerializer.Serialize(arguments, ToolJson)] = new AiAnswerResultDto(name, run);
                        return JsonSerializer.Serialize(run, ToolJson);
                    },
                    turns),
                cancellationToken);
        }
        catch (AiProviderException ex)
        {
            _logger.LogWarning(ex, "AI provider call failed.");
            await _usage.FailAsync(reservation, ex.InputTokens, ex.OutputTokens);
            return Failure(ex.Notice ?? AiNotices.ProviderUnavailable);
        }
        catch (Exception ex)
        {
            // Usage is unknown (timeout, cancellation, bug), so keep the worst case booked.
            _logger.LogError(ex, "AI question failed unexpectedly.");
            await _usage.FailAsync(reservation, reservation.MaxInputTokens, reservation.MaxOutputTokens);
            return Failure(AiNotices.ProviderUnavailable);
        }

        await _usage.CompleteAsync(reservation, result.InputTokens, result.OutputTokens);
        return new AiAnswerDto { Succeeded = true, Answer = result.Answer, Results = shown.Values.ToList() };
    }

    /// <summary>
    /// The history comes from the browser, so its size is capped here. The newest turns are kept.
    /// It only helps the model understand the question; figures always come from the functions.
    /// </summary>
    private List<AiTurn> Trim(IReadOnlyList<AiChatTurnDto>? history)
    {
        var turns = new List<AiTurn>();
        if (history is null)
            return turns;

        var room = _options.MaxHistoryChars;
        for (var i = history.Count - 1; i >= 0 && turns.Count < _options.MaxHistoryTurns; i--)
        {
            var question = history[i]?.Question?.Trim();
            if (string.IsNullOrEmpty(question))
                continue;

            var answer = history[i].Answer?.Trim() ?? string.Empty;
            var data = history[i].Data?.Trim();
            // One large table must not push out the rest of the conversation.
            question = Cut(question, _options.MaxHistoryChars / 4);
            // The figures travel with the question: put into the answer, the model copies them into its own replies.
            if (!string.IsNullOrEmpty(data))
            {
                question += $"\n(App note, not typed by the user. Figures shown for this: {Cut(data, _options.MaxHistoryChars / 2)})";
                if (answer.Length == 0)
                    answer = "Shown on screen.";
            }
            answer = Cut(answer, _options.MaxHistoryChars / 2);
            if (answer.Length == 0 || question.Length + answer.Length > room)
                break;

            room -= question.Length + answer.Length;
            turns.Insert(0, new AiTurn(question, answer));
        }

        return turns;
    }

    private static string Cut(string text, int length) => text.Length <= length ? text : text[..Math.Max(0, length)];

    private static AiAnswerDto Failure(AiNotice notice) => new()
    {
        Code = notice.Code,
        Message = notice.Message,
        MessageRomanUrdu = notice.MessageRomanUrdu
    };
}
