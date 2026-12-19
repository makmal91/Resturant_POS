namespace POSSystem.Application.ProductRecipes.DTOs;

public class ProductTypeDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public bool AllowDirectSale { get; set; }
    public bool AllowPurchase { get; set; }
    public bool IsStockItem { get; set; }
    public bool IsRecipeRequired { get; set; }
    public bool IsBatchRequired { get; set; }
    public bool IsService { get; set; }
}

public class ProductRecipeDetailDto
{
    public int Id { get; set; }
    public int RawMaterialProductId { get; set; }
    public string RawMaterialName { get; set; } = string.Empty;
    public string RawMaterialCode { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public int? UnitId { get; set; }
    public string? UnitName { get; set; }
}

public class ProductRecipeDto
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public int BranchId { get; set; }
    public List<ProductRecipeDetailDto> Details { get; set; } = new();
}

public class SaveProductRecipeDetailDto
{
    public int RawMaterialProductId { get; set; }
    public decimal Quantity { get; set; }
    public int? UnitId { get; set; }
}

public class CreateProductRecipeDto
{
    public int ProductId { get; set; }
    public string Name { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public int BusinessId { get; set; }
    public int BranchId { get; set; }
    public List<SaveProductRecipeDetailDto> Details { get; set; } = new();
}

public class UpdateProductRecipeDto
{
    public string Name { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public int BusinessId { get; set; }
    public int BranchId { get; set; }
    public List<SaveProductRecipeDetailDto> Details { get; set; } = new();
}

/// <summary>Runtime expansion of a sale line into ingredient stock requirements.</summary>
public class RecipeStockLine
{
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public int? VariantId { get; set; }
    public decimal BaseQuantity { get; set; }
    public int? UnitId { get; set; }
    public decimal UnitQuantity { get; set; }
    public string BaseUnitName { get; set; } = "base unit";
}

public class RecipeSaleResolution
{
    /// <summary>When true, deduct recipe ingredients instead of the finished product.</summary>
    public bool UseRecipeDeduction { get; set; }
    public int SoldProductId { get; set; }
    public decimal SoldBaseQuantity { get; set; }
    public IReadOnlyList<RecipeStockLine> IngredientLines { get; set; } = Array.Empty<RecipeStockLine>();
    /// <summary>COGS for this sold qty = sum(ingredient base qty × ingredient cost).</summary>
    public decimal RecipeCogs { get; set; }
}
