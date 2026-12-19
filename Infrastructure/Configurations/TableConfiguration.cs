using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using POSSystem.Domain;

namespace POSSystem.Infrastructure.Configurations;

public class TableConfiguration : IEntityTypeConfiguration<Table>
{
    public void Configure(EntityTypeBuilder<Table> builder)
    {
        builder.ToTable("Tables");
        builder.HasKey(t => t.Id);

        builder.Property(t => t.TableNumber).IsRequired();
        builder.Property(t => t.Name).HasMaxLength(50);
        builder.Property(t => t.Capacity).IsRequired();
        builder.Property(t => t.Floor).HasMaxLength(50);
        builder.Property(t => t.Status).HasConversion<int>();

        builder.HasIndex(t => t.BranchId).HasDatabaseName("idx_table_branchid");
        builder.HasIndex(t => new { t.BranchId, t.TableNumber })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0")
            .HasDatabaseName("idx_table_branch_number");
        builder.HasIndex(t => t.Status).HasDatabaseName("idx_table_status");

        builder.HasMany(t => t.Orders)
            .WithOne(o => o.Table)
            .HasForeignKey(o => o.TableId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasMany(t => t.TableOrders)
            .WithOne(o => o.Table)
            .HasForeignKey(o => o.TableId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class TableOrderConfiguration : IEntityTypeConfiguration<TableOrder>
{
    public void Configure(EntityTypeBuilder<TableOrder> builder)
    {
        builder.ToTable("TableOrders");
        builder.HasKey(o => o.Id);
        builder.Property(o => o.Status).HasConversion<int>();
        builder.Property(o => o.Notes).HasMaxLength(500);

        builder.HasIndex(o => new { o.BusinessId, o.BranchId, o.Status })
            .HasDatabaseName("IX_TableOrders_Branch_Status");
        builder.HasIndex(o => o.TableId).HasDatabaseName("IX_TableOrders_TableId");
        builder.HasIndex(o => o.SaleInvoiceId).HasDatabaseName("IX_TableOrders_SaleInvoiceId");

        builder.HasOne(o => o.SplitFromOrder)
            .WithMany()
            .HasForeignKey(o => o.SplitFromOrderId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(o => o.MergedIntoOrder)
            .WithMany()
            .HasForeignKey(o => o.MergedIntoOrderId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}

public class TableOrderItemConfiguration : IEntityTypeConfiguration<TableOrderItem>
{
    public void Configure(EntityTypeBuilder<TableOrderItem> builder)
    {
        builder.ToTable("TableOrderItems");
        builder.HasKey(i => i.Id);
        builder.Property(i => i.Qty).HasPrecision(18, 4);
        builder.Property(i => i.UnitPrice).HasPrecision(18, 2);
        builder.Property(i => i.DiscountAmount).HasPrecision(18, 2);
        builder.Property(i => i.TaxPercent).HasPrecision(18, 2);
        builder.Property(i => i.LineTotal).HasPrecision(18, 2);
        builder.Property(i => i.ItemNote).HasMaxLength(500);

        builder.HasOne(i => i.TableOrder)
            .WithMany(o => o.Items)
            .HasForeignKey(i => i.TableOrderId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(i => i.Product)
            .WithMany()
            .HasForeignKey(i => i.ProductId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(i => i.Variant)
            .WithMany()
            .HasForeignKey(i => i.VariantId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(i => i.Unit)
            .WithMany()
            .HasForeignKey(i => i.UnitId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
