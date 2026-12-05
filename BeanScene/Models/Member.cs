using BeanScene.Data;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BeanScene.Models
{
    [Index(nameof(AspNetUserId), IsUnique = true)]
    public class Member
    {
        [Key]
        [Display(Name = "Member No.")]
        public int MemberNo { get; set; }

        [Required]
        public required string AspNetUserId { get; set; }

        [ForeignKey(nameof(AspNetUserId))]
        [DeleteBehavior(DeleteBehavior.Restrict)]
        public ApplicationUser? AspNetUser { get; set; }

        // Navigation Property
        public ICollection<Reservation> Reservations { get; set; }
    }
}
