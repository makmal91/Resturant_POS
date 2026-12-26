using Microsoft.EntityFrameworkCore;
using POSSystem.Application.Ai.Interfaces;
using POSSystem.Domain;
using POSSystem.Infrastructure.Data;

namespace POSSystem.Infrastructure.Repositories;

public class AiSettingsRepository : IAiSettingsRepository
{
    private readonly POSDbContext _context;

    public AiSettingsRepository(POSDbContext context)
    {
        _context = context;
    }

    public Task<AiSettings?> GetAsync(CancellationToken cancellationToken = default) =>
        _context.AiSettings.OrderBy(s => s.Id).FirstOrDefaultAsync(cancellationToken);

    public async Task SaveAsync(AiSettings settings, CancellationToken cancellationToken = default)
    {
        if (settings.Id == 0)
            _context.AiSettings.Add(settings);

        await _context.SaveChangesAsync(cancellationToken);
    }
}
