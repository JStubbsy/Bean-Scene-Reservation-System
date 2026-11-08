using System.ComponentModel.DataAnnotations;

namespace BeanScene.Models
{
    public class SittingType
    {
        [Key]
        public int SittingTypeId { get; set; }

        [Required]
        [Display(Name = "Sitting Type")]
        [StringLength(50, MinimumLength = 2, ErrorMessage = "Name must be between 2-50 characters.")]
        public required string Name { get; set; }

        // Associations (navigation properties)
        public ICollection<Sitting>? Sittings { get; set; }
    }
}
