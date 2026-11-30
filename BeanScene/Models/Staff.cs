using BeanScene.Data;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BeanScene.Models
{
    [Index(nameof(AspNetUserId), IsUnique = true)]
    public class Staff
    {
        [Key]
        [Display(Name = "Staff ID")]
        public int StaffId { get; set; }

        [Required]
        public required string AspNetUserId { get; set; } = string.Empty;

        [ForeignKey(nameof(AspNetUserId))]
        [DeleteBehavior(DeleteBehavior.Restrict)]  // Stops cascade delete action
        public ApplicationUser? AspNetUser { get; set; }

    }
}
