namespace POSSystem.Domain;

/// <summary>
/// One component of a package/deal. The package itself is a normal <see cref="Product"/>
/// of type "Package" (so POS, invoices, prices and reports keep working with ProductId).
/// Quantity is always stored in the component's BASE unit.
/// </summary>
public class ProductPackageItem
{
    public int Id { get; set; }
    public int PackageProductId { get; set; }
    public int ComponentProductId { get; set; }
    public decimal Quantity { get; set; }
    public int BusinessId { get; set; }
    public int BranchId { get; set; }

    public virtual Product PackageProduct { get; set; } = null!;
    public virtual Product ComponentProduct { get; set; } = null!;
}
