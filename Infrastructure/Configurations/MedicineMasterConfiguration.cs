using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using POSSystem.Domain;

namespace POSSystem.Infrastructure.Configurations;

public class MedicineCompanyConfiguration : IEntityTypeConfiguration<MedicineCompany>
{
    public void Configure(EntityTypeBuilder<MedicineCompany> builder)
    {
        builder.ToTable("MedicineCompanies");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Name).IsRequired().HasMaxLength(200);
        builder.Property(x => x.IsActive).HasDefaultValue(true);
        builder.HasIndex(x => new { x.BusinessId, x.BranchId, x.Name })
            .HasDatabaseName("IX_MedicineCompanies_Business_Branch_Name");
        builder.HasOne(x => x.Branch)
            .WithMany()
            .HasForeignKey(x => x.BranchId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class MedicineGenericConfiguration : IEntityTypeConfiguration<MedicineGeneric>
{
    public void Configure(EntityTypeBuilder<MedicineGeneric> builder)
    {
        builder.ToTable("MedicineGenerics");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Name).IsRequired().HasMaxLength(200);
        builder.Property(x => x.Description).HasMaxLength(500);
        builder.Property(x => x.IsActive).HasDefaultValue(true);
        builder.HasIndex(x => new { x.BusinessId, x.BranchId, x.Name })
            .HasDatabaseName("IX_MedicineGenerics_Business_Branch_Name");
        builder.HasOne(x => x.Branch)
            .WithMany()
            .HasForeignKey(x => x.BranchId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
