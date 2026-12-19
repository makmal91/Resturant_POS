namespace POSSystem.Application.Packing.DTOs;

/// <summary>One raw material of a packing run (quantities in the raw material's base unit).</summary>
public class PackingMaterialDto
{
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string BaseUnitName { get; set; } = string.Empty;
    public decimal QuantityPerPack { get; set; }
    public decimal TotalQuantity { get; set; }
    public decimal UnitCost { get; set; }
    public decimal TotalCost { get; set; }
}

public class PackingListItemDto
{
    public int Id { get; set; }
    public string PackingNo { get; set; } = string.Empty;
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public int WarehouseId { get; set; }
    public string WarehouseName { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public string BaseUnitName { get; set; } = string.Empty;
    public decimal UnitCost { get; set; }
    public decimal TotalCost { get; set; }
    public DateTime PackingDate { get; set; }
    public bool IsCancelled { get; set; }
}

public class PackingListResultDto
{
    public List<PackingListItemDto> Packings { get; set; } = new();
    public int TotalRecords { get; set; }
    public int TotalPages { get; set; }
    public int CurrentPage { get; set; }
}

public class PackingDto : PackingListItemDto
{
    public string? Remarks { get; set; }
    public List<PackingMaterialDto> Materials { get; set; } = new();
}

/// <summary>
/// A product that can be packed: it keeps its own stock. Materials is the recipe, if any, used to
/// pre-fill the form (empty when the product has no recipe).
/// </summary>
public class PackableProductDto
{
    public int Id { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string ProductCode { get; set; } = string.Empty;
    public string BaseUnitName { get; set; } = string.Empty;
    public List<PackingMaterialDto> Materials { get; set; } = new();
}

public class PackingMaterialUnitDto
{
    public int Id { get; set; }
    public string UnitName { get; set; } = string.Empty;
    public decimal ConversionFactor { get; set; }
    public bool IsBaseUnit { get; set; }
}

/// <summary>A product that can be used up by packing (it keeps its own stock).</summary>
public class PackingMaterialOptionDto
{
    public int Id { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string ProductCode { get; set; } = string.Empty;
    public string BaseUnitName { get; set; } = string.Empty;
    /// <summary>Cost per base unit.</summary>
    public decimal CostPrice { get; set; }
    public List<PackingMaterialUnitDto> Units { get; set; } = new();
}

public class SavePackingMaterialDto
{
    public int ProductId { get; set; }
    /// <summary>Quantity used for ONE pack, in the chosen unit.</summary>
    public decimal Quantity { get; set; }
    /// <summary>ProductUnit id of the raw material; empty = base unit.</summary>
    public int? UnitId { get; set; }
}

public class SavePackingDto
{
    /// <summary>
    /// Raw materials used for one pack. When empty, the product's active recipe is used.
    /// </summary>
    public List<SavePackingMaterialDto> Materials { get; set; } = new();

    public int BusinessId { get; set; }
    public int BranchId { get; set; }
    public int ProductId { get; set; }
    public int WarehouseId { get; set; }
    /// <summary>How many packs to make, in the product's base unit.</summary>
    public decimal Quantity { get; set; }
    public DateTime PackingDate { get; set; } = DateTime.UtcNow;
    public string? Remarks { get; set; }
}
