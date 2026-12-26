using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using POSSystem.Domain;

namespace POSSystem.Infrastructure.Configurations;

public class ReturnNoteConfiguration : IEntityTypeConfiguration<ReturnNote>
{
    public void Configure(EntityTypeBuilder<ReturnNote> builder)
    {
        builder.ToTable("ReturnNotes");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Type).HasConversion<int>();
        builder.Property(x => x.RefundMethod).HasConversion<int>();
        builder.Property(x => x.ReturnNo).IsRequired().HasMaxLength(120);
        builder.Property(x => x.SourceNo).IsRequired().HasMaxLength(100);
        builder.Property(x => x.PartyName).HasMaxLength(200);
        builder.Property(x => x.TotalAmount).HasColumnType("decimal(18,2)");
        builder.Property(x => x.CreditAmount).HasColumnType("decimal(18,2)");
        builder.Property(x => x.RefundAmount).HasColumnType("decimal(18,2)");
        builder.Property(x => x.Reason).HasMaxLength(500);
        builder.Property(x => x.CreatedByName).HasMaxLength(200);
        builder.HasMany(x => x.Items)
            .WithOne(i => i.ReturnNote)
            .HasForeignKey(i => i.ReturnNoteId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(x => new { x.BusinessId, x.BranchId, x.Type, x.ReturnDate });
        builder.HasIndex(x => new { x.BusinessId, x.BranchId, x.Type, x.SourceId });
        builder.HasIndex(x => new { x.BusinessId, x.BranchId, x.ReturnNo }).IsUnique().HasFilter("[IsDeleted] = 0");
    }
}

public class ReturnNoteItemConfiguration : IEntityTypeConfiguration<ReturnNoteItem>
{
    public void Configure(EntityTypeBuilder<ReturnNoteItem> builder)
    {
        builder.ToTable("ReturnNoteItems");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.ProductName).HasMaxLength(300);
        builder.Property(x => x.UnitName).HasMaxLength(100);
        builder.Property(x => x.Quantity).HasColumnType("decimal(18,4)");
        builder.Property(x => x.BaseQuantity).HasColumnType("decimal(18,4)");
        builder.Property(x => x.Amount).HasColumnType("decimal(18,2)");
        builder.Property(x => x.BatchNo).HasMaxLength(100);
    }
}
