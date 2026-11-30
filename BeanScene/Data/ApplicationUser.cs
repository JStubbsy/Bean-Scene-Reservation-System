using BeanScene.Models;
using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;
namespace BeanScene.Data;
// Add profile data for application users by adding properties to the ApplicationUser class
public class ApplicationUser : IdentityUser // Id, UserName, Email, PhoneNumber, and Password are inherited from IdentityUser (AspNetUsers table)
{
    [Required]
    [StringLength(50)]
    [RegularExpression(@"^[A-Za-z\s'\-]+$", ErrorMessage = "Letters, hyphens, apostrophes and spaces only")]
    [Display(Name = "First Name")]
    public string FirstName { get; set; } = string.Empty;

    [Required]
    [StringLength(50)]
    [RegularExpression(@"^[A-Za-z\s'\-]+$", ErrorMessage = "Letters, hyphens, apostrophes and spaces only")]
    [Display(Name = "Last Name")]
    public string LastName { get; set; } = string.Empty;

    // Links to other entities
    public Member? Members { get; set; }
    public Staff? Staff { get; set; }
}
