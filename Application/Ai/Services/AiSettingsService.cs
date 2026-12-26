using Microsoft.Extensions.Options;
using POSSystem.Application.Ai.DTOs;
using POSSystem.Application.Ai.Interfaces;
using POSSystem.Application.Ai.Options;
using POSSystem.Application.License.Interfaces;
using POSSystem.Domain;

namespace POSSystem.Application.Ai.Services;

public sealed class AiSettingsService : IAiSettingsService
{
    private readonly IAiSettingsRepository _repository;
    private readonly ISecretProtector _protector;
    private readonly ILicenseService _licenseService;
    private readonly AiDefaultOptions _defaults;

    public AiSettingsService(
        IAiSettingsRepository repository,
        ISecretProtector protector,
        ILicenseService licenseService,
        IOptions<AiOptions> options)
    {
        _repository = repository;
        _protector = protector;
        _licenseService = licenseService;
        _defaults = options.Value.Defaults;
    }

    private bool LicenseAllowsAi => _licenseService.GetActivePayload()?.AiAllowed == true;

    public async Task<AiSettingsDto> GetAsync(CancellationToken cancellationToken = default)
    {
        var settings = await _repository.GetAsync(cancellationToken) ?? CreateDefault();
        return ToDto(settings);
    }

    public async Task<AiSettingsDto> UpdateAsync(UpdateAiSettingsDto dto, CancellationToken cancellationToken = default)
    {
        var model = dto.Model!.Trim();
        var timeZoneId = dto.TimeZoneId!.Trim();
        var newKey = dto.ApiKey?.Trim();

        if (model.Length == 0)
            throw new ArgumentException("Model name is required.");
        if (!TimeZoneInfo.TryFindSystemTimeZoneById(timeZoneId, out _))
            throw new ArgumentException($"Unknown time zone '{timeZoneId}'.");
        if (dto.ClearApiKey && !string.IsNullOrEmpty(newKey))
            throw new ArgumentException("Send either a new API key or a request to clear it, not both.");
        if (dto.IsEnabled!.Value && !LicenseAllowsAi)
            throw new InvalidOperationException("Your license does not include the AI Assistant.");

        var settings = await _repository.GetAsync(cancellationToken) ?? CreateDefault();

        if (dto.ClearApiKey)
        {
            settings.ApiKeyProtected = null;
            settings.ApiKeyUpdatedAt = null;
        }
        else if (!string.IsNullOrEmpty(newKey))
        {
            settings.ApiKeyProtected = _protector.Protect(newKey);
            settings.ApiKeyUpdatedAt = DateTime.UtcNow;
        }

        if (dto.IsEnabled.Value && ReadKey(settings) == null)
            throw new ArgumentException("Enter an API key before enabling AI.");

        settings.IsEnabled = dto.IsEnabled.Value;
        settings.Model = model;
        settings.MonthlyQuestionLimit = dto.MonthlyQuestionLimit!.Value;
        settings.DailyLimit = dto.DailyLimit!.Value;
        settings.MonthlyCostLimitUsd = dto.MonthlyCostLimitUsd!.Value;
        settings.MaxInputTokens = dto.MaxInputTokens!.Value;
        settings.MaxOutputTokens = dto.MaxOutputTokens!.Value;
        settings.WarningPercent = dto.WarningPercent!.Value;
        settings.InputPricePerMillionUsd = dto.InputPricePerMillionUsd!.Value;
        settings.OutputPricePerMillionUsd = dto.OutputPricePerMillionUsd!.Value;
        settings.UsdPkrRate = dto.UsdPkrRate!.Value;
        settings.TimeZoneId = timeZoneId;

        await _repository.SaveAsync(settings, cancellationToken);
        return ToDto(settings);
    }

    private string? ReadKey(AiSettings settings) =>
        string.IsNullOrEmpty(settings.ApiKeyProtected) ? null : _protector.Unprotect(settings.ApiKeyProtected);

    private AiSettings CreateDefault() => new()
    {
        IsEnabled = false,
        Model = _defaults.Model,
        MonthlyQuestionLimit = _defaults.MonthlyQuestionLimit,
        DailyLimit = _defaults.DailyLimit,
        MonthlyCostLimitUsd = _defaults.MonthlyCostLimitUsd,
        MaxInputTokens = _defaults.MaxInputTokens,
        MaxOutputTokens = _defaults.MaxOutputTokens,
        WarningPercent = _defaults.WarningPercent,
        InputPricePerMillionUsd = _defaults.InputPricePerMillionUsd,
        OutputPricePerMillionUsd = _defaults.OutputPricePerMillionUsd,
        UsdPkrRate = _defaults.UsdPkrRate,
        TimeZoneId = _defaults.TimeZoneId
    };

    private AiSettingsDto ToDto(AiSettings s)
    {
        var hasKey = !string.IsNullOrEmpty(s.ApiKeyProtected);
        return new AiSettingsDto
        {
            LicenseAllowsAi = LicenseAllowsAi,
            IsEnabled = s.IsEnabled,
            Model = s.Model,
            HasApiKey = hasKey,
            ApiKeyUnreadable = hasKey && ReadKey(s) == null,
            ApiKeyUpdatedAt = s.ApiKeyUpdatedAt,
            MonthlyQuestionLimit = s.MonthlyQuestionLimit,
            DailyLimit = s.DailyLimit,
            MonthlyCostLimitUsd = s.MonthlyCostLimitUsd,
            MaxInputTokens = s.MaxInputTokens,
            MaxOutputTokens = s.MaxOutputTokens,
            WarningPercent = s.WarningPercent,
            InputPricePerMillionUsd = s.InputPricePerMillionUsd,
            OutputPricePerMillionUsd = s.OutputPricePerMillionUsd,
            UsdPkrRate = s.UsdPkrRate,
            TimeZoneId = s.TimeZoneId
        };
    }
}
