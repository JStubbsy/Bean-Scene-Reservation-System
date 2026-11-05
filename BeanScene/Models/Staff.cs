using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace BeanScene.Models
{
    [Index(nameof(AspNetUserId), IsUnique = true)]
    public class Staff
    {
        [Key]
        [Display(Name = "Staff ID")]
        public int StaffId { get; set; }

        [Required]
        [DeleteBehavior(DeleteBehavior.Restrict)]  // Stops cascade delete action
        public required ApplicationUser AspNetUser { get; set; }

        public string AspNetUserId { get; set; } = string.Empty;
    }
}
