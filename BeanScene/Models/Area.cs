using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace BeanScene.Models
{
    [Index(nameof(Name), IsUnique = true)]
    public class Area
    {
        [Key]
        public int AreaId { get; set; }

        [Required(ErrorMessage = "Area name is required")]
        [StringLength(50)]
        [Display(Name = "Area")]
        public string? Name { get; set; }   

        // Navigation Property
        //ICollection<DiningTable> Tables { get; set; }
    }
}
