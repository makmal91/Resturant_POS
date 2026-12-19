namespace POSSystem.Domain;

/// <summary>
/// Batch-wise inventory for medical module. Product-level stock remains on StockLedger;
/// this table tracks remaining qty per batch (base units).
/// </summary>
public class ProductBatch
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public int? VariantId { get; set; }
    public int WarehouseId { get; set; }
    public string BatchNo { get; set; } = string.Empty;
    public DateTime? ExpiryDate { get; set; }
    public decimal PurchaseRate { get; set; }

    /// <summary>
    /// MRP per base unit (MRPBase). Persisted as SaleRate for backward compatibility.
    /// POS unit price = SaleRate × selected unit ConversionFactor.
    /// </summary>
    public decimal SaleRate { get; set; }
    /// <summary>Remaining quantity in base units.</summary>
    public decimal Qty { get; set; }
    public int BusinessId { get; set; }
    public int BranchId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public int CreatedBy { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public int? UpdatedBy { get; set; }

    public virtual Product Product { get; set; } = null!;
    public virtual ProductVariant? Variant { get; set; }
    public virtual Warehouse Warehouse { get; set; } = null!;
}
