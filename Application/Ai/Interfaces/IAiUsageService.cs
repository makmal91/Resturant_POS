using POSSystem.Application.Ai.DTOs;
using POSSystem.Application.Common.DTOs;

namespace POSSystem.Application.Ai.Interfaces;

/// <summary>An accepted question: the worst-case cost is already booked against the limits.</summary>
public sealed record AiReservation(
    int LogId,
    string ApiKey,
    string Model,
    int MaxInputTokens,
    int MaxOutputTokens,
    decimal InputPricePerMillionUsd,
    decimal OutputPricePerMillionUsd);

public interface IAiUsageService
{
    Task<AiStatusDto> GetStatusAsync(CancellationToken cancellationToken = default);

    /// <exception cref="AiBlockedException">AI is off or a limit is reached.</exception>
    Task<AiReservation> ReserveAsync(AiCaller caller, int estimatedInputTokens, CancellationToken cancellationToken = default);

    Task CompleteAsync(AiReservation reservation, int inputTokens, int outputTokens);
    Task FailAsync(AiReservation reservation, int inputTokens, int outputTokens);

    Task<AiUsagePageDto> GetUsageAsync(PagedListQueryDto query, CancellationToken cancellationToken = default);
}
