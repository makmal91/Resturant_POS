namespace POSSystem.Domain;

/// <summary>
/// Database-driven product behaviour (retail / restaurant / medical / service).
/// Named ProductTypeDefinition to avoid clash with legacy MenuItem ProductType enum.
/// </summary>
public class ProductTypeDefinition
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
    public bool IsActive { get; set; } = true;

    public virtual ICollection<Product> Products { get; set; } = new List<Product>();
}

/// <summary>
/// Product bill-of-materials (POS recipe). Distinct from legacy MenuItem <see cref="Recipe"/>.
/// Mapped to tables Recipe / RecipeDetails.
/// </summary>
public class ProductRecipe
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public string Name { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public int BusinessId { get; set; }
    public int BranchId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public virtual Product Product { get; set; } = null!;
    public virtual ICollection<ProductRecipeDetail> Details { get; set; } = new List<ProductRecipeDetail>();
}

public class ProductRecipeDetail
{
    public int Id { get; set; }
    public int RecipeId { get; set; }
    public int RawMaterialProductId { get; set; }
    public decimal Quantity { get; set; }
    public int? UnitId { get; set; }

    public virtual ProductRecipe Recipe { get; set; } = null!;
    public virtual Product RawMaterialProduct { get; set; } = null!;
    public virtual ProductUnit? Unit { get; set; }
}
