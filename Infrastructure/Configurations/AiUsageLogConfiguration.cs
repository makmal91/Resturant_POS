using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using POSSystem.Domain;

namespace POSSystem.Infrastructure.Configurations;

public class AiUsageLogConfiguration : IEntityTypeConfiguration<AiUsageLog>
{
    public void Configure(EntityTypeBuilder<AiUsageLog> builder)
    {
        builder.ToTable("AiUsageLogs");
        builder.HasKey(l => l.Id);

        builder.Property(l => l.Model).IsRequired().HasMaxLength(100);
        builder.Property(l => l.CostUsd).HasPrecision(18, 8);

        // Limit checks sum usage from the start of the current day or month.
        builder.HasIndex(l => l.CreatedAt).HasDatabaseName("idx_aiusagelogs_createdat");
    }
}
