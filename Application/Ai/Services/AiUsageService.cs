using Microsoft.Extensions.Options;
using POSSystem.Application.Ai.DTOs;
using POSSystem.Application.Ai.Interfaces;
using POSSystem.Application.Ai.Options;
using POSSystem.Application.Common.DTOs;
using POSSystem.Application.License.Interfaces;
using POSSystem.Domain;

namespace POSSystem.Application.Ai.Services;

/// <summary>
/// Every limit is checked here. Limits are per client database: the daily and monthly
/// counts are shared by all users and branches.
/// </summary>
public sealed class AiUsageService : IAiUsageService
{
    private readonly IAiUsageRepository _usage;
    private readonly IAiSettingsRepository _settings;
    private readonly ISecretProtector _protector;
    private readonly ILicenseService _licenseService;
    private readonly string _defaultTimeZoneId;

    private readonly AiSupportOptions _support;

    public AiUsageService(
        IAiUsageRepository usage,
        IAiSettingsRepository settings,
        ISecretProtector protector,
        ILicenseService licenseService,
        IOptions<AiOptions> options)
    {
        _usage = usage;
        _settings = settings;
        _protector = protector;
        _licenseService = licenseService;
        _defaultTimeZoneId = options.Value.Defaults.TimeZoneId;
        _support = options.Value.Support;
    }

    public async Task<AiStatusDto> GetStatusAsync(CancellationToken cancellationToken = default)
    {
        AiSettings settings;
        try
        {
            (settings, _) = await RequireReadyAsync(cancellationToken);
        }
        catch (AiBlockedException ex)
        {
            return Unavailable(WithSupport(new AiStatusDto()), ex.Notice);
        }

        var totals = await GetTotalsAsync(settings.TimeZoneId, cancellationToken);
        var worstCase = Cost(settings.MaxInputTokens, settings.MaxOutputTokens,
            settings.InputPricePerMillionUsd, settings.OutputPricePerMillionUsd);

        var status = new AiStatusDto
        {
            IsAvailable = true,
            MonthlyUsed = totals.MonthQuestions,
            MonthlyLimit = settings.MonthlyQuestionLimit,
            DailyUsed = totals.DayQuestions,
            DailyLimit = settings.DailyLimit,
            IsWarning =
                Reaches(totals.MonthQuestions, settings.MonthlyQuestionLimit, settings.WarningPercent) ||
                Reaches(totals.DayQuestions, settings.DailyLimit, settings.WarningPercent) ||
                Reaches(totals.MonthCostUsd, settings.MonthlyCostLimitUsd, settings.WarningPercent)
        };

        WithSupport(status);
        var reached = FindReachedLimit(settings, totals, worstCase);
        return reached == null ? status : Unavailable(status, reached);
    }

    public async Task<AiReservation> ReserveAsync(AiCaller caller, int estimatedInputTokens, CancellationToken cancellationToken = default)
    {
        var (settings, apiKey) = await RequireReadyAsync(cancellationToken);

        if (estimatedInputTokens > settings.MaxInputTokens)
            throw new AiBlockedException(AiNotices.QuestionTooLong);

        var worstCase = Cost(settings.MaxInputTokens, settings.MaxOutputTokens,
            settings.InputPricePerMillionUsd, settings.OutputPricePerMillionUsd);

        var logId = await _usage.RunExclusiveAsync(async () =>
        {
            var totals = await GetTotalsAsync(settings.TimeZoneId, cancellationToken);
            var reached = FindReachedLimit(settings, totals, worstCase);
            if (reached != null)
                throw new AiBlockedException(reached);

            var log = new AiUsageLog
            {
                BusinessId = caller.BusinessId,
                BranchId = caller.BranchId,
                UserId = caller.UserId,
                Model = settings.Model,
                CostUsd = worstCase,
                Status = AiUsageStatus.Reserved
            };
            await _usage.AddAsync(log, cancellationToken);
            return log.Id;
        }, cancellationToken);

        return new AiReservation(logId, apiKey, settings.Model, settings.MaxInputTokens, settings.MaxOutputTokens,
            settings.InputPricePerMillionUsd, settings.OutputPricePerMillionUsd);
    }

    // Settling ignores request cancellation: the money is spent even if the user closed the panel.
    public Task CompleteAsync(AiReservation reservation, int inputTokens, int outputTokens) =>
        SettleAsync(reservation, inputTokens, outputTokens, AiUsageStatus.Completed);

    public Task FailAsync(AiReservation reservation, int inputTokens, int outputTokens) =>
        SettleAsync(reservation, inputTokens, outputTokens, AiUsageStatus.Failed);

    private Task SettleAsync(AiReservation r, int inputTokens, int outputTokens, AiUsageStatus status) =>
        _usage.SettleAsync(r.LogId, inputTokens, outputTokens,
            Cost(inputTokens, outputTokens, r.InputPricePerMillionUsd, r.OutputPricePerMillionUsd),
            status, CancellationToken.None);

    public async Task<AiUsagePageDto> GetUsageAsync(PagedListQueryDto query, CancellationToken cancellationToken = default)
    {
        var settings = await _settings.GetAsync(cancellationToken);
        var page = await _usage.GetPagedAsync(query, cancellationToken);
        var totals = await GetTotalsAsync(settings?.TimeZoneId ?? _defaultTimeZoneId, cancellationToken);
        var rate = settings?.UsdPkrRate ?? 0;

        if (rate > 0)
        {
            foreach (var row in page.Data)
                row.CostPkr = Math.Round(row.CostUsd * rate, 4);
        }

        return new AiUsagePageDto
        {
            Data = page.Data,
            TotalRecords = page.TotalRecords,
            TotalPages = page.TotalPages,
            CurrentPage = page.CurrentPage,
            MonthlyQuestions = totals.MonthQuestions,
            MonthlyQuestionLimit = settings?.MonthlyQuestionLimit ?? 0,
            MonthlyCostUsd = totals.MonthCostUsd,
            MonthlyCostLimitUsd = settings?.MonthlyCostLimitUsd ?? 0,
            MonthlyCostPkr = rate > 0 ? Math.Round(totals.MonthCostUsd * rate, 2) : null
        };
    }

    private async Task<(AiSettings Settings, string ApiKey)> RequireReadyAsync(CancellationToken cancellationToken)
    {
        if (_licenseService.GetActivePayload()?.AiAllowed != true)
            throw new AiBlockedException(AiNotices.NotLicensed);

        var settings = await _settings.GetAsync(cancellationToken);
        if (settings is not { IsEnabled: true })
            throw new AiBlockedException(AiNotices.Disabled);

        var apiKey = string.IsNullOrEmpty(settings.ApiKeyProtected)
            ? null
            : _protector.Unprotect(settings.ApiKeyProtected);
        if (apiKey == null)
            throw new AiBlockedException(AiNotices.NotConfigured);

        return (settings, apiKey);
    }

    private Task<AiUsageTotals> GetTotalsAsync(string timeZoneId, CancellationToken cancellationToken)
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
        var today = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, zone).Date;
        var firstOfMonth = new DateTime(today.Year, today.Month, 1);

        return _usage.GetTotalsAsync(
            TimeZoneInfo.ConvertTimeToUtc(today, zone),
            TimeZoneInfo.ConvertTimeToUtc(firstOfMonth, zone),
            cancellationToken);
    }

    private AiStatusDto WithSupport(AiStatusDto status)
    {
        status.SupportWebsite = _support.Website;
        status.SupportPhones = _support.Phones;
        return status;
    }

    private static AiNotice? FindReachedLimit(AiSettings settings, AiUsageTotals totals, decimal worstCase)
    {
        if (totals.MonthQuestions >= settings.MonthlyQuestionLimit)
            return AiNotices.MonthlyLimit;
        if (totals.DayQuestions >= settings.DailyLimit)
            return AiNotices.DailyLimit;
        // Stop before the question that could cross the budget, not after it.
        if (totals.MonthCostUsd + worstCase > settings.MonthlyCostLimitUsd)
            return AiNotices.CostLimit;
        return null;
    }

    private static bool Reaches(decimal used, decimal limit, int percent) =>
        limit > 0 && used * 100 >= limit * percent;

    private static decimal Cost(int inputTokens, int outputTokens, decimal inputPrice, decimal outputPrice) =>
        (inputTokens * inputPrice + outputTokens * outputPrice) / 1_000_000m;

    private static AiStatusDto Unavailable(AiStatusDto status, AiNotice notice)
    {
        status.IsAvailable = false;
        status.Code = notice.Code;
        status.Message = notice.Message;
        status.MessageRomanUrdu = notice.MessageRomanUrdu;
        return status;
    }
}
