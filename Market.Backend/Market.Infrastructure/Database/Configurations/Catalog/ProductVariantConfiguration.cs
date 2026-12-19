namespace Market.Infrastructure.Database.Configurations.Catalog;

public class ProductVariantConfiguration : IEntityTypeConfiguration<ProductVariantEntity>
{
    public void Configure(EntityTypeBuilder<ProductVariantEntity> builder)
    {
        builder
            .ToTable("ProductVariants");

        builder
            .Property(x => x.Size)
            .HasMaxLength(ProductVariantEntity.Constraints.SizeMaxLength);

        builder
            .Property(x => x.Color)
            .HasMaxLength(ProductVariantEntity.Constraints.ColorMaxLength);

        builder 
            .Property(x=>x.Dimension)
            .HasMaxLength(ProductVariantEntity.Constraints.DimensionMaxLength);
            

        builder
            .Property(x => x.Price)
            .HasPrecision(18, 2);

        builder
                     .HasOne(x => x.Product)
                     .WithMany()
                     .HasForeignKey(x => x.ProductId)
                     .OnDelete(DeleteBehavior.Restrict);


    }
}

