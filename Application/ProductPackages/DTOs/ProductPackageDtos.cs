namespace POSSystem.Application.ProductPackages.DTOs;

public class PackageItemDto
{
    public int Id { get; set; }
    public int ComponentProductId { get; set; }
    public string ComponentName { get; set; } = string.Empty;
    public string ComponentCode { get; set; } = string.Empty;
    /// <summary>Always in the component's base unit.</summary>
    public decimal Quantity { get; set; }
    public string BaseUnitName { get; set; } = string.Empty;
    /// <summary>true = the component keeps its own stock; false = it is made from a recipe.</summary>
    public bool ComponentTracksStock { get; set; }
}

public class PackageDto
{
    /// <summary>Product id of the package.</summary>
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public decimal SellingPrice { get; set; }
    public decimal CostPrice { get; set; }
    public bool IsActive { get; set; }
    public int BranchId { get; set; }
    public List<PackageItemDto> Items { get; set; } = new();
}

public class PackageListItemDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public decimal SellingPrice { get; set; }
    public bool IsActive { get; set; }
    public int ItemCount { get; set; }
}

public class PackageListResultDto
{
    public List<PackageListItemDto> Packages { get; set; } = new();
    public int TotalRecords { get; set; }
    public int TotalPages { get; set; }
    public int CurrentPage { get; set; }
}

public class PackageComponentUnitDto
{
    public int Id { get; set; }
    public string UnitName { get; set; } = string.Empty;
    public decimal ConversionFactor { get; set; }
    public bool IsBaseUnit { get; set; }
}

public class PackageComponentOptionDto
{
    public int Id { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string ProductCode { get; set; } = string.Empty;
    public string BaseUnitName { get; set; } = string.Empty;
    public decimal SellingPrice { get; set; }
    /// <summary>Cost per base unit.</summary>
    public decimal CostPrice { get; set; }
    public List<PackageComponentUnitDto> Units { get; set; } = new();
}

public class SavePackageItemDto
{
    public int ComponentProductId { get; set; }
    /// <summary>Quantity in the chosen unit; converted to the base unit on save.</summary>
    public decimal Quantity { get; set; }
    /// <summary>ProductUnit id of the component; empty = base unit.</summary>
    public int? UnitId { get; set; }
}

public class SavePackageDto
{
    public string Name { get; set; } = string.Empty;
    public string? Code { get; set; }
    public string? Description { get; set; }
    public int CategoryId { get; set; }
    public decimal SellingPrice { get; set; }
    public bool IsActive { get; set; } = true;
    public int BusinessId { get; set; }
    public int BranchId { get; set; }
    public List<SavePackageItemDto> Items { get; set; } = new();
}
