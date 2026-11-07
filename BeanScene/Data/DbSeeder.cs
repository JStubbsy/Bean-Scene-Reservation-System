using BeanScene.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BeanScene.Data
{
    public static class DbSeeder
    {
        public static async Task SeedAsync(IServiceProvider services, IConfiguration configuration)
        {
            var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
            var context = services.GetRequiredService<ApplicationDbContext>();

            foreach (var role in new[] { "manager", "staff", "member" })
            {
                if (!await roleManager.RoleExistsAsync(role)) // Checks if the role already exists
                    await roleManager.CreateAsync(new IdentityRole(role)); // Creates the role only when missing
            }

            var managerEmail = "manager@beanscene.com";
            var managerUser = await userManager.FindByEmailAsync(managerEmail); // Null if the manager doesn't exist

            if (managerUser == null) // Only creates the user when missing
            {
                var password = configuration["ManagerPassword"]; // Reads password from appsettings.json

                managerUser = new ApplicationUser
                {
                    UserName = managerEmail,
                    Email = managerEmail,
                    EmailConfirmed = true,
                    FirstName = "Bean",
                    LastName = "Manager"
                };

                var result = await userManager.CreateAsync(managerUser, password); // Saves user, hashing the password

                if (result.Succeeded)
                {
                    await userManager.AddToRoleAsync(managerUser, "manager"); // Links user to manager role
                }
                else
                {
                    return; // Stops so no Staff row is created for a failed user
                }
            }

            // Runs so manager also gets a Staff ID
            if (!await context.Staff.AnyAsync(s => s.AspNetUserId == managerUser.Id))
            {
                context.Staff.Add(new Staff { AspNetUserId = managerUser.Id }); // Links Staff row to manager's user ID
                await context.SaveChangesAsync(); // Saves to database, generating the StaffId
            }
        }
    }
}