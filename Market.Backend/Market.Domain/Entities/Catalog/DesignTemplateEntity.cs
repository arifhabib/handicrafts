using Market.Domain.Common;

namespace Market.Domain.Entities.Catalog
{

    public class DesignTemplateEntity : BaseEntity
    {
        public string Name { get; set; } = string.Empty;
        public string ImageUrl { get; set; } = string.Empty;
        public int PersonalizationTypeId { get; set; }
        public PersonalizationTypeEntity? PersonalizationType { get; set; }
        public bool IsEnabled { get; set; }
        public static class Constraints
        {
            public const int NameMaxLength = 100;
            public const int ImageUrlMaxLength = 500;
        }
    
    
    }
        
}
