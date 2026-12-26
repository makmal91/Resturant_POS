using POSSystem.Application.Ai.DTOs;
using POSSystem.Application.Common.DTOs;
using POSSystem.Domain;

namespace POSSystem.Application.Ai.Interfaces;

public sealed record AiUsageTotals(int MonthQuestions, int DayQuestions, decimal MonthCostUsd);

public interface IAiUsageRepository
{
    /// <summary>
    /// Runs <paramref name="action"/> while holding a database-wide lock, so that two requests
    /// cannot both pass the same limit check.
    /// </summary>
    Task<T> RunExclusiveAsync<T>(Func<Task<T>> action, CancellationToken cancellationToken = default);

    Task<AiUsageTotals> GetTotalsAsync(DateTime dayStartUtc, DateTime monthStartUtc, CancellationToken cancellationToken = default);
    Task AddAsync(AiUsageLog log, CancellationToken cancellationToken = default);
    Task SettleAsync(int id, int inputTokens, int outputTokens, decimal costUsd, AiUsageStatus status, CancellationToken cancellationToken = default);
    Task<PagedResultDto<AiUsageRowDto>> GetPagedAsync(PagedListQueryDto query, CancellationToken cancellationToken = default);
}
