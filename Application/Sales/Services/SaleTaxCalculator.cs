namespace POSSystem.Application.Sales.Services;

/// <summary>Item-wise sales-tax maths shared by every sale path.</summary>
public static class SaleTaxCalculator
{
    /// <summary>
    /// Tax and line total for a line whose net (after item discount) is <paramref name="net"/>.
    /// Exclusive: tax is added on top. Inclusive: the price already contains the tax, which is extracted.
    /// </summary>
    public static (decimal Tax, decimal LineTotal) ForLine(decimal net, decimal taxPercent, bool inclusive)
    {
        if (taxPercent <= 0)
            return (0m, net);

        return inclusive
            ? (Math.Round(net * taxPercent / (100m + taxPercent), 2), net)
            : (Math.Round(net * taxPercent / 100m, 2), net + Math.Round(net * taxPercent / 100m, 2));
    }
}
