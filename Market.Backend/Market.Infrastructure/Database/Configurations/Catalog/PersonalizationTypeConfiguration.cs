namespace Market.Infrastructure.Database.Configurations.Catalog;

public class PersonalizationTypeConfiguration : IEntityTypeConfiguration<PersonalizationTypeEntity>
{
    public void Configure(EntityTypeBuilder<PersonalizationTypeEntity> builder)
    {
        builder
            .ToTable("PersonalizationTypes");

        builder
            .Property(x => x.Name)
            .IsRequired()
            .HasMaxLength(PersonalizationTypeEntity.Constraints.NameMaxLength);

        builder
            .Property(x => x.Description)
            .HasMaxLength(PersonalizationTypeEntity.Constraints.DescriptionMaxLength);

        builder
            .Property(x => x.PriceKm)
            .HasPrecision(18, 2);

        builder
            .Property(x => x.IsEnabled)
            .IsRequired();
    }
}
