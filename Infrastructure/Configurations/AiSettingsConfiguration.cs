using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using POSSystem.Domain;

namespace POSSystem.Infrastructure.Configurations;

public class AiSettingsConfiguration : IEntityTypeConfiguration<AiSettings>
{
    public void Configure(EntityTypeBuilder<AiSettings> builder)
    {
        builder.ToTable("AiSettings");
        builder.HasKey(s => s.Id);

        builder.Property(s => s.Model).IsRequired().HasMaxLength(100);
        builder.Property(s => s.TimeZoneId).IsRequired().HasMaxLength(100);
        builder.Property(s => s.MonthlyCostLimitUsd).HasPrecision(18, 6);
        builder.Property(s => s.InputPricePerMillionUsd).HasPrecision(18, 6);
        builder.Property(s => s.OutputPricePerMillionUsd).HasPrecision(18, 6);
        builder.Property(s => s.UsdPkrRate).HasPrecision(18, 4);
    }
}
