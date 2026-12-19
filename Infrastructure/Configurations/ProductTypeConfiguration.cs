using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using POSSystem.Domain;

namespace POSSystem.Infrastructure.Configurations;

public class ProductTypeConfiguration : IEntityTypeConfiguration<ProductTypeDefinition>
{
    public void Configure(EntityTypeBuilder<ProductTypeDefinition> builder)
    {
        builder.ToTable("ProductTypes");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Name).IsRequired().HasMaxLength(100);
        builder.Property(x => x.Code).IsRequired().HasMaxLength(50);
        builder.HasIndex(x => x.Code).IsUnique().HasDatabaseName("IX_ProductTypes_Code");
    }
}

public class ProductRecipeConfiguration : IEntityTypeConfiguration<ProductRecipe>
{
    public void Configure(EntityTypeBuilder<ProductRecipe> builder)
    {
        // Table name "Recipe" (singular) — distinct from legacy "Recipes" (MenuItem BOM).
        builder.ToTable("Recipe");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Name).IsRequired().HasMaxLength(200);

        builder.HasOne(x => x.Product)
            .WithMany()
            .HasForeignKey(x => x.ProductId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.BusinessId, x.BranchId, x.ProductId, x.IsActive })
            .HasDatabaseName("IX_Recipe_Product_Active");

        builder.HasMany(x => x.Details)
            .WithOne(d => d.Recipe)
            .HasForeignKey(d => d.RecipeId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class ProductRecipeDetailConfiguration : IEntityTypeConfiguration<ProductRecipeDetail>
{
    public void Configure(EntityTypeBuilder<ProductRecipeDetail> builder)
    {
        builder.ToTable("RecipeDetails");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Quantity).HasPrecision(18, 6);

        builder.HasOne(x => x.RawMaterialProduct)
            .WithMany()
            .HasForeignKey(x => x.RawMaterialProductId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Unit)
            .WithMany()
            .HasForeignKey(x => x.UnitId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.RecipeId).HasDatabaseName("IX_RecipeDetails_RecipeId");
    }
}
