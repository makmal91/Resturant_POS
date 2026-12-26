using POSSystem.Domain;

namespace POSSystem.Application.Ai.Interfaces;

public interface IAiSettingsRepository
{
    /// <summary>The single settings row, or null when nothing has been saved yet.</summary>
    Task<AiSettings?> GetAsync(CancellationToken cancellationToken = default);
    Task SaveAsync(AiSettings settings, CancellationToken cancellationToken = default);
}
