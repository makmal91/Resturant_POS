using POSSystem.Domain;

namespace POSSystem.Application.Dashboard;

/// <summary>
/// Moving average cost. Stock bought, opened, packed or adjusted carries its own cost; everything
/// else (sales, returns from customers, transfers) moves at the average held at that moment. The
/// ledger and the stock reports both use this, so the two stay equal.
/// </summary>
public static class StockValuation
{
    private static readonly HashSet<StockLedgerType> CostTypes = new()
    {
        StockLedgerType.PurchaseEntry, StockLedgerType.PurchaseReturn, StockLedgerType.PurchaseReversal,
        StockLedgerType.Opening, StockLedgerType.OpeningReversal, StockLedgerType.ProductionIn,
        StockLedgerType.Adjustment, StockLedgerType.AdjustmentReversal
    };

    public readonly record struct Movement(StockLedgerType Type, decimal Quantity, decimal Amount);

    /// <summary>Average cost of one base unit after the movements, given in the order they were recorded.</summary>
    public static decimal UnitCost(IEnumerable<Movement> movements, decimal fallbackUnitCost)
    {
        decimal quantity = 0, value = 0, unitCost = 0;
        foreach (var movement in movements)
        {
            var current = unitCost > 0 ? unitCost : fallbackUnitCost;
            var carriesCost = CostTypes.Contains(movement.Type) && movement.Amount > 0 && movement.Quantity != 0;
            var change = !carriesCost ? movement.Quantity * current
                : movement.Quantity > 0 ? movement.Amount : -movement.Amount;

            // Nothing (or less than nothing) was on hand: what comes in starts a new average.
            if (quantity <= 0 && movement.Quantity > 0)
                value = (quantity + movement.Quantity) * (change / movement.Quantity);
            else
                value += change;

            quantity += movement.Quantity;
            if (quantity > 0 && value > 0)
                unitCost = value / quantity;
            else
                value = quantity * (unitCost > 0 ? unitCost : fallbackUnitCost);
        }

        return unitCost > 0 ? unitCost : fallbackUnitCost;
    }

    public static decimal Value(decimal onHand, decimal unitCost) => onHand <= 0 ? 0m : onHand * unitCost;
}
