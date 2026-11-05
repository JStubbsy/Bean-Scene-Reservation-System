using Microsoft.EntityFrameworkCore;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace BeanScene.Models
{
    [Index(nameof(AspNetUserId), IsUnique = true)]
    public class Member
    {
        [Key]
        [Display(Name = "Member No.")]
        public int MemberNo { get; set; }

        [Required]
        [DeleteBehavior(DeleteBehavior.Restrict)]  // Stops cascade delete action
        public required ApplicationUser AspNetUser { get; set; }
        public string AspNetUserId { get; set; } = string.Empty;
    }
}
