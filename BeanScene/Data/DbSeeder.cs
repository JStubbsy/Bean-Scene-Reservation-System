using BeanScene.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;

namespace BeanScene.Data
{
    public static class DbSeeder
    {
        #region Seed data


        // Roles to seed 
        private static readonly string[] Roles =
        [
            "Member",
            "Staff",
            "Manager"
        ];

        // Users to seed. PasswordKey is the appsettings.json key holding that user's password
        private static readonly SeedUser[] Users =
        [
            new(
                FirstName: "Bean",
                LastName: "Manager",
                Email: "manager@beanscene.com",
                PasswordKey: "ManagerPassword",
                Roles: ["Manager", "Staff"]
            ),
            new(
                FirstName: "Steve",
                LastName: "Staff",
                Email: "staff@beanscene.com",
                PasswordKey: "SeedUserPassword",
                Roles: ["Staff"]
            ),
            new(
                FirstName: "Megan",
                LastName: "Member",
                Email: "member@beanscene.com",
                PasswordKey: "SeedUserPassword",
                Roles: ["Member"]
            ),
            new(
                FirstName: "Ned",
                LastName: "No-roles",
                Email: "noroles@beanscene.com",
                PasswordKey: "SeedUserPassword",
                Roles: []
            )
        ];


        #endregion


        #region Public methods


        /// <summary>
        /// Seeds roles, users and Staff rows. Called from Program.cs.
        /// </summary>
        public static async Task SeedAsync(IServiceProvider services, IConfiguration configuration)
        {
            await SeedRolesAsync(services);
            await SeedUsersAsync(services, configuration);
        }


        #endregion


        #region Helpers


        /// <summary>
        /// Creates each role if it doesn't already exist
        /// </summary>
        private static async Task SeedRolesAsync(IServiceProvider services)
        {
            var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();

            foreach (var role in Roles)
            {
                if (!await roleManager.RoleExistsAsync(role)) // Checks if the role already exists
                {
                    await roleManager.CreateAsync(new IdentityRole(role)); // Creates the role only when missing
                }
            }
        }

        /// <summary>
        /// Creates each seed user
        /// </summary>
        private static async Task SeedUsersAsync(IServiceProvider services, IConfiguration configuration)
        {
            var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
            var context = services.GetRequiredService<ApplicationDbContext>();

            foreach (var seedUser in Users)
            {
                await CreateUserAsync(userManager, context, configuration, seedUser);
            }
        }

        /// <summary>
        /// Creates a user if they do not exist, assigns roles,
        /// and adds a Staff row for staff/manager users.
        /// </summary>
        /// <exception cref="Exception"></exception>
        private static async Task CreateUserAsync(
            UserManager<ApplicationUser> userManager,
            ApplicationDbContext context,
            IConfiguration configuration,
            SeedUser seedUser)
        {
            var user = await userManager.FindByEmailAsync(seedUser.Email); // Null if the user doesn't exist

            if (user == null) // Only creates the user when missing
            {
                var password = configuration[seedUser.PasswordKey] // Reads password from appsettings.json
                    ?? throw new Exception($"Missing '{seedUser.PasswordKey}'.");

                user = new ApplicationUser
                {
                    UserName = seedUser.Email,
                    Email = seedUser.Email,
                    EmailConfirmed = true, // Skip email confirmation
                    FirstName = seedUser.FirstName,
                    LastName = seedUser.LastName,
                    PhoneNumber = seedUser.Phone
                };

                var result = await userManager.CreateAsync(user, password); // Saves user, hashing the password

                if (!result.Succeeded)
                {
                    throw new Exception($"Failed to create seed user '{seedUser.Email}'.");
                }
            }

            // Assign roles not already assigned
            foreach (var role in seedUser.Roles)
            {
                if (!await userManager.IsInRoleAsync(user, role))
                {
                    await userManager.AddToRoleAsync(user, role);
                }
            }

            // Staff and manager users get a Staff row (and StaffId)
            if (seedUser.Roles.Contains("Staff") &&
                !await context.Staff.AnyAsync(s => s.AspNetUserId == user.Id))
            {
                context.Staff.Add(new Staff { AspNetUserId = user.Id }); // Links Staff row to user ID
                await context.SaveChangesAsync(); // Saves to database, generating the StaffId
            }

            // Member users get a Member row (and MemberNo)
            if (seedUser.Roles.Contains("Member") &&
                !await context.Members.AnyAsync(m => m.AspNetUserId == user.Id))
            {
                context.Members.Add(new Member { AspNetUserId = user.Id });
                await context.SaveChangesAsync();
            }
        }

        /// <summary>
        /// A read-only type to hold user data for seeding
        /// </summary>
        private sealed record SeedUser(
            string FirstName,
            string LastName,
            string Email,
            string PasswordKey,
            string[] Roles,
            string? Phone = null
        );


        #endregion
    }
}