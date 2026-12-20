namespace POSSystem.Domain;

/// <summary>Configurable sales-tax rate (e.g. "GST 18%", "Reduced 5%", "Exempt 0%"). Assigned per product.</summary>
public class TaxRate : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    /// <summary>Percentage, e.g. 18 means 18%.</summary>
    public decimal Rate { get; set; }
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;

    public virtual Branch Branch { get; set; } = null!;
}
