using POSSystem.Application.Ai.DTOs;

namespace POSSystem.Application.Ai.Interfaces;

public interface IAiChatService
{
    Task<AiAnswerDto> AskAsync(
        string question, IReadOnlyList<AiChatTurnDto>? history, AiCaller caller, CancellationToken cancellationToken = default);
}
