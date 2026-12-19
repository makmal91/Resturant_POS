using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using POSSystem.Domain;

namespace POSSystem.Infrastructure.Configurations;

public class KitchenSectionConfiguration : IEntityTypeConfiguration<KitchenSection>
{
    public void Configure(EntityTypeBuilder<KitchenSection> builder)
    {
        builder.ToTable("KitchenSections");
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Name).IsRequired().HasMaxLength(100);
        builder.Property(s => s.IsActive).HasDefaultValue(true);
        builder.HasIndex(s => new { s.BusinessId, s.BranchId, s.Name })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0")
            .HasDatabaseName("IX_KitchenSections_Business_Branch_Name");
    }
}

public class KitchenOrderConfiguration : IEntityTypeConfiguration<KitchenOrder>
{
    public void Configure(EntityTypeBuilder<KitchenOrder> builder)
    {
        builder.ToTable("KitchenOrders");
        builder.HasKey(o => o.Id);
        builder.Property(o => o.Status).HasConversion<int>();
        builder.Property(o => o.TicketNo).HasMaxLength(30);
        builder.Property(o => o.CreatedAt).HasDefaultValueSql("GETUTCDATE()");

        builder.HasOne(o => o.Order)
            .WithMany()
            .HasForeignKey(o => o.OrderId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(o => o.TableOrder)
            .WithMany()
            .HasForeignKey(o => o.TableOrderId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(o => o.OrderId).HasDatabaseName("IX_KitchenOrders_OrderId");
        builder.HasIndex(o => o.TableOrderId).HasDatabaseName("IX_KitchenOrders_TableOrderId");
        builder.HasIndex(o => new { o.BusinessId, o.BranchId, o.Status })
            .HasDatabaseName("IX_KitchenOrders_Branch_Status");
    }
}

public class KitchenOrderItemConfiguration : IEntityTypeConfiguration<KitchenOrderItem>
{
    public void Configure(EntityTypeBuilder<KitchenOrderItem> builder)
    {
        builder.ToTable("KitchenOrderItems");
        builder.HasKey(i => i.Id);
        builder.Property(i => i.Qty).HasPrecision(18, 4);
        builder.Property(i => i.Notes).HasMaxLength(500);
        builder.Property(i => i.Status).HasConversion<int>();

        builder.HasOne(i => i.KitchenOrder)
            .WithMany(o => o.Items)
            .HasForeignKey(i => i.KitchenOrderId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(i => i.Product)
            .WithMany()
            .HasForeignKey(i => i.ProductId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
