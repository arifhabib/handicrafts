using System;
using System.Collections.Generic;
using System.Text;

namespace Market.Infrastructure.Database.Configurations.Catalog
{
    public class DesignTemplateConfiguration : IEntityTypeConfiguration<DesignTemplateEntity>
    {
        public void Configure (EntityTypeBuilder<DesignTemplateEntity>builder)
        {
            
                builder
                    .ToTable("DesignTemplates");

                builder
                    .Property(x => x.Name)
                    .IsRequired()
                    .HasMaxLength(DesignTemplateEntity.Constraints.NameMaxLength);

                builder
                    .Property(x=>x.ImageUrl)
                    .IsRequired ()
                    .HasMaxLength(DesignTemplateEntity.Constraints.ImageUrlMaxLength);


                builder
                    .HasOne(x => x.PersonalizationType)
                    .WithMany()
                    .HasForeignKey(x => x.PersonalizationTypeId)
                    .OnDelete(DeleteBehavior.Restrict);
            
        }

    }
}
