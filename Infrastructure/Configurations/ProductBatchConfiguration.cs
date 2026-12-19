using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using POSSystem.Domain;

namespace POSSystem.Infrastructure.Configurations;

public class ProductBatchConfiguration : IEntityTypeConfiguration<ProductBatch>
{
    public void Configure(EntityTypeBuilder<ProductBatch> builder)
    {
        builder.ToTable("ProductBatches");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.BatchNo).IsRequired().HasMaxLength(100);
        builder.Property(x => x.PurchaseRate).HasPrecision(18, 4);
        builder.Property(x => x.SaleRate).HasPrecision(18, 4);
        builder.Property(x => x.Qty).HasPrecision(18, 4);
        builder.Property(x => x.CreatedAt).HasDefaultValueSql("GETUTCDATE()");

        builder.HasOne(x => x.Product)
            .WithMany()
            .HasForeignKey(x => x.ProductId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Variant)
            .WithMany()
            .HasForeignKey(x => x.VariantId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Warehouse)
            .WithMany()
            .HasForeignKey(x => x.WarehouseId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.BusinessId, x.BranchId, x.WarehouseId, x.ProductId, x.VariantId, x.BatchNo })
            .IsUnique()
            .HasDatabaseName("IX_ProductBatches_UniqueBatch");

        builder.HasIndex(x => new { x.BusinessId, x.BranchId, x.ProductId, x.Qty })
            .HasDatabaseName("IX_ProductBatches_Product_Qty");
    }
}
