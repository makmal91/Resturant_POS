using POSSystem.Application.Dashboard.DTOs;

namespace POSSystem.Application.Dashboard;

/// <summary>Current stock per product, variant and warehouse. Shared by the dashboard and the AI Assistant.</summary>
public interface IStockLevelReader
{
    /// <param name="businessId">Business to read.</param>
    /// <param name="branchId">A branch, or 0 for all branches of the business.</param>
    Task<List<StockAlertItemDto>> GetAsync(int businessId, int branchId, CancellationToken cancellationToken = default);
}

public static class StockLevelRules
{
    /// <summary>Has stock left, but no more than the product's alert level.</summary>
    public static bool IsLowStock(this StockAlertItemDto item) =>
        item.Quantity > 0 && item.AlertLevel.HasValue && item.Quantity <= item.AlertLevel.Value;
}
