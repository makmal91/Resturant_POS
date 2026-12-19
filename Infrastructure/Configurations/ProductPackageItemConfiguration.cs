using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using POSSystem.Domain;

namespace POSSystem.Infrastructure.Configurations;

public class ProductPackageItemConfiguration : IEntityTypeConfiguration<ProductPackageItem>
{
    public void Configure(EntityTypeBuilder<ProductPackageItem> builder)
    {
        builder.ToTable("ProductPackageItems");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Quantity).HasPrecision(18, 6);

        builder.HasOne(x => x.PackageProduct)
            .WithMany()
            .HasForeignKey(x => x.PackageProductId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.ComponentProduct)
            .WithMany()
            .HasForeignKey(x => x.ComponentProductId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.BusinessId, x.BranchId, x.PackageProductId })
            .HasDatabaseName("IX_ProductPackageItems_Package");
    }
}
