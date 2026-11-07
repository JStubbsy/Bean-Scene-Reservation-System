using BeanScene.Models;
using Microsoft.AspNetCore.Identity;

namespace BeanScene.Data
{
    public static class DbSeeder
    {
        public static async Task SeedAsync(IServiceProvider services, IConfiguration configuration)
        {
            var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

            foreach (var role in new[] { "manager", "staff", "member" })
            {
                if (!await roleManager.RoleExistsAsync(role)) // Checks the database to see if the roles already exists
                    await roleManager.CreateAsync(new IdentityRole(role)); // Creates the role only when it is missing
            }

            var managerEmail = "manager@beanscene.com";
            if (await userManager.FindByEmailAsync(managerEmail) == null) // Only continues if no user with "manager@beanscene.com" email exists yet
            {
                var password = configuration["ManagerPassword"]; // Reads password from appsettings.json

                var managerUser = new ApplicationUser // Creates a new user object
                {
                    UserName = managerEmail,
                    Email = managerEmail,
                    EmailConfirmed = true,
                    FirstName = "Bean",
                    LastName = "Manager"
                };

                var result = await userManager.CreateAsync(managerUser, password); // Saves the user, hashing the password
                if (result.Succeeded)
                {
                    await userManager.AddToRoleAsync(managerUser, "manager"); // Links the new user to the manager role in AspNetUserRoles
                }
            }
        }
    }
}