using POSSystem.Application.Ai.DTOs;

namespace POSSystem.Application.Ai.Interfaces;

public interface IAiSettingsService
{
    Task<AiSettingsDto> GetAsync(CancellationToken cancellationToken = default);

    /// <exception cref="ArgumentException">A value is not acceptable.</exception>
    /// <exception cref="InvalidOperationException">The license does not include AI.</exception>
    Task<AiSettingsDto> UpdateAsync(UpdateAiSettingsDto dto, CancellationToken cancellationToken = default);
}
