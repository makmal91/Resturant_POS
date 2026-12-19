namespace POSSystem.Domain;

/// <summary>
/// A packing / production run: raw materials (from the product's recipe) go out of stock and the
/// finished, own-stock product (e.g. a 500 g dry fruit pack) comes in. The stock movements themselves
/// live in <see cref="StockLedger"/> rows that reference this entry. Quantity is in the product's BASE unit.
/// </summary>
public class PackingEntry
{
    public int Id { get; set; }
    public string PackingNo { get; set; } = string.Empty;
    public int ProductId { get; set; }
    public int WarehouseId { get; set; }
    public decimal Quantity { get; set; }
    /// <summary>Cost of one packed unit = raw material cost / quantity.</summary>
    public decimal UnitCost { get; set; }
    public decimal TotalCost { get; set; }
    public DateTime PackingDate { get; set; } = DateTime.UtcNow;
    public string? Remarks { get; set; }
    public bool IsCancelled { get; set; }
    public DateTime? CancelledAt { get; set; }
    public int BusinessId { get; set; }
    public int BranchId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public virtual Product Product { get; set; } = null!;
    public virtual Warehouse Warehouse { get; set; } = null!;
}
