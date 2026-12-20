namespace POSSystem.Application.Medical.DTOs;

public class ProductBatchDto
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public int? VariantId { get; set; }
    public int WarehouseId { get; set; }
    public string BatchNo { get; set; } = string.Empty;
    public DateTime? ExpiryDate { get; set; }
    public decimal PurchaseRate { get; set; }
    public decimal SaleRate { get; set; }
    public decimal Qty { get; set; }
    public bool IsExpired { get; set; }
    public bool IsNearExpiry { get; set; }
    public string? Warning { get; set; }
}

public class MedicalBatchInfoDto
{
    public int? ProductBatchId { get; set; }
    public string BatchNo { get; set; } = string.Empty;
    public DateTime? ExpiryDate { get; set; }
    public decimal? MRP { get; set; }
    public decimal Qty { get; set; }
    public string Source { get; set; } = string.Empty;
    public bool IsNearExpiry { get; set; }
    public string? Warning { get; set; }
}

public class SaleBatchRequestLine
{
    /// <summary>When true (wholesale pricing) the line keeps its resolved price instead of the batch MRP rate.</summary>
    public bool KeepLinePrice { get; set; }
    public int ProductId { get; set; }
    public int? VariantId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public int UnitId { get; set; }
    public decimal Quantity { get; set; }
    public decimal ConversionFactor { get; set; }
    public decimal BaseQuantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal DiscountPercent { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TaxPercent { get; set; }
    public string? ItemNote { get; set; }
    /// <summary>Null = auto FIFO. Set for manual batch selection.</summary>
    public int? ProductBatchId { get; set; }
}

public class SaleBatchAllocatedLine
{
    public int ProductId { get; set; }
    public int? VariantId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public int UnitId { get; set; }
    public decimal Quantity { get; set; }
    public decimal ConversionFactor { get; set; }
    public decimal BaseQuantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal DiscountPercent { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TaxPercent { get; set; }
    public string? ItemNote { get; set; }
    public int? ProductBatchId { get; set; }
    public string? BatchNo { get; set; }
    public DateTime? ExpiryDate { get; set; }
    public string? NearExpiryWarning { get; set; }
}

public class SaleBatchAllocationResult
{
    public List<SaleBatchAllocatedLine> Lines { get; set; } = new();
    public List<string> Warnings { get; set; } = new();
}

public class PurchaseBatchIntakeLine
{
    public int ProductId { get; set; }
    public int? VariantId { get; set; }
    public string BatchNo { get; set; } = string.Empty;
    public DateTime? ExpiryDate { get; set; }
    public decimal PurchaseRate { get; set; }
    public decimal SaleRate { get; set; }
    public decimal QtyInBase { get; set; }
}
