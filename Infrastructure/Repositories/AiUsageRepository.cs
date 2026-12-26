using Microsoft.EntityFrameworkCore;
using POSSystem.Application.Ai.DTOs;
using POSSystem.Application.Ai.Interfaces;
using POSSystem.Application.Common.DTOs;
using POSSystem.Domain;
using POSSystem.Infrastructure.Data;

namespace POSSystem.Infrastructure.Repositories;

/// <summary>
/// AI usage is counted for the whole client database, so these queries ignore the tenant
/// filter on purpose.
/// </summary>
public class AiUsageRepository : IAiUsageRepository
{
    private readonly POSDbContext _context;

    public AiUsageRepository(POSDbContext context)
    {
        _context = context;
    }

    public Task<T> RunExclusiveAsync<T>(Func<Task<T>> action, CancellationToken cancellationToken = default)
    {
        var strategy = _context.Database.CreateExecutionStrategy();
        return strategy.ExecuteAsync(async () =>
        {
            _context.ChangeTracker.Clear(); // a retry must not re-insert the previous attempt

            await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
            await _context.Database.ExecuteSqlRawAsync(
                @"DECLARE @result INT;
                  EXEC @result = sp_getapplock @Resource = N'AiUsageReserve', @LockMode = 'Exclusive',
                       @LockOwner = 'Transaction', @LockTimeout = 10000;
                  IF @result < 0 THROW 51000, 'Could not lock AI usage.', 1;",
                cancellationToken);

            var value = await action();
            await transaction.CommitAsync(cancellationToken);
            return value;
        });
    }

    // A question counts unless it failed before the provider billed anything.
    private IQueryable<AiUsageLog> Counted() =>
        _context.AiUsageLogs.IgnoreQueryFilters().AsNoTracking()
            .Where(l => !l.IsDeleted && (l.Status != AiUsageStatus.Failed || l.InputTokens + l.OutputTokens > 0));

    public async Task<AiUsageTotals> GetTotalsAsync(DateTime dayStartUtc, DateTime monthStartUtc, CancellationToken cancellationToken = default)
    {
        var month = await Counted()
            .Where(l => l.CreatedAt >= monthStartUtc)
            .GroupBy(_ => 1)
            .Select(g => new
            {
                Questions = g.Count(),
                Today = g.Sum(l => l.CreatedAt >= dayStartUtc ? 1 : 0),
                Cost = g.Sum(l => l.CostUsd)
            })
            .FirstOrDefaultAsync(cancellationToken);

        return month == null
            ? new AiUsageTotals(0, 0, 0m)
            : new AiUsageTotals(month.Questions, month.Today, month.Cost);
    }

    public async Task AddAsync(AiUsageLog log, CancellationToken cancellationToken = default)
    {
        _context.AiUsageLogs.Add(log);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task SettleAsync(int id, int inputTokens, int outputTokens, decimal costUsd, AiUsageStatus status, CancellationToken cancellationToken = default)
    {
        var log = await _context.AiUsageLogs.IgnoreQueryFilters()
            .FirstAsync(l => l.Id == id, cancellationToken);

        log.InputTokens = inputTokens;
        log.OutputTokens = outputTokens;
        log.CostUsd = costUsd;
        log.Status = status;

        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<PagedResultDto<AiUsageRowDto>> GetPagedAsync(PagedListQueryDto query, CancellationToken cancellationToken = default)
    {
        var (page, pageSize) = query.Normalize();

        var rows =
            from log in _context.AiUsageLogs.IgnoreQueryFilters().AsNoTracking()
            where !log.IsDeleted
            join user in _context.Users.IgnoreQueryFilters().AsNoTracking() on log.UserId equals user.Id into users
            from user in users.DefaultIfEmpty()
            select new { Log = log, UserName = user != null ? user.FullName : "" };

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim();
            rows = rows.Where(r => r.UserName.Contains(search) || r.Log.Model.Contains(search));
        }

        var total = await rows.CountAsync(cancellationToken);
        var descending = query.IsDescending();

        rows = query.SortBy?.Trim().ToLowerInvariant() switch
        {
            "username" => descending ? rows.OrderByDescending(r => r.UserName) : rows.OrderBy(r => r.UserName),
            "costusd" => descending ? rows.OrderByDescending(r => r.Log.CostUsd) : rows.OrderBy(r => r.Log.CostUsd),
            "inputtokens" => descending ? rows.OrderByDescending(r => r.Log.InputTokens) : rows.OrderBy(r => r.Log.InputTokens),
            "outputtokens" => descending ? rows.OrderByDescending(r => r.Log.OutputTokens) : rows.OrderBy(r => r.Log.OutputTokens),
            "createdat" => descending ? rows.OrderByDescending(r => r.Log.CreatedAt) : rows.OrderBy(r => r.Log.CreatedAt),
            _ => rows.OrderByDescending(r => r.Log.CreatedAt)
        };

        var items = await rows.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);

        return new PagedResultDto<AiUsageRowDto>
        {
            Data = items.Select(r => new AiUsageRowDto
            {
                Id = r.Log.Id,
                CreatedAt = DateTime.SpecifyKind(r.Log.CreatedAt, DateTimeKind.Utc),
                UserId = r.Log.UserId,
                UserName = r.UserName,
                Model = r.Log.Model,
                InputTokens = r.Log.InputTokens,
                OutputTokens = r.Log.OutputTokens,
                CostUsd = r.Log.CostUsd,
                Status = r.Log.Status.ToString()
            }).ToList(),
            TotalRecords = total,
            TotalPages = (int)Math.Ceiling(total / (double)pageSize),
            CurrentPage = page
        };
    }
}
