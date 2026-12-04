using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using BeanScene.Data;
using BeanScene.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;

namespace BeanScene.Tests.Infrastructure
{
    /// <summary>
    /// Shared setup for the BeanScene unit tests.
    /// Every test gets its own EF Core in-memory database, so tests never share data.
    /// </summary>
    public abstract class BeanSceneTestBase
    {
        protected const string StaffUserId = "staff-user-id";
        protected const string MemberUserId = "member-user-id";
        protected const string OtherMemberUserId = "other-member-user-id";

        // Creates a fresh in-memory database with the seeded areas/tables from OnModelCreating
        protected static ApplicationDbContext CreateContext()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

            var context = new ApplicationDbContext(options);
            context.Database.EnsureCreated(); // applies HasData seed (Areas + 30 DiningTables)
            return context;
        }

        // Adds the users, staff/member rows, a sitting type and an open + closed sitting
        protected static async Task<SeedData> SeedAsync(ApplicationDbContext context)
        {
            context.Users.AddRange(
                new ApplicationUser { Id = StaffUserId, UserName = "staff@test.com", Email = "staff@test.com", FirstName = "Sam", LastName = "Staff" },
                new ApplicationUser { Id = MemberUserId, UserName = "member@test.com", Email = "member@test.com", FirstName = "Mia", LastName = "Member" },
                new ApplicationUser { Id = OtherMemberUserId, UserName = "other@test.com", Email = "other@test.com", FirstName = "Oli", LastName = "Other" });

            var staff = new Staff { AspNetUserId = StaffUserId };
            var member = new Member { AspNetUserId = MemberUserId };
            var otherMember = new Member { AspNetUserId = OtherMemberUserId };
            var dinner = new SittingType { Name = "Dinner" };

            context.AddRange(staff, member, otherMember, dinner);
            await context.SaveChangesAsync();

            var openSitting = new Sitting
            {
                ScheduledBy = staff.StaffId,
                SittingTypeId = dinner.SittingTypeId,
                SittingDate = DateOnly.FromDateTime(DateTime.Today.AddDays(3)),
                StartTime = new TimeOnly(17, 0),
                EndTime = new TimeOnly(22, 0),
                Capacity = 50,
                IsClosed = false
            };
            var closedSitting = new Sitting
            {
                ScheduledBy = staff.StaffId,
                SittingTypeId = dinner.SittingTypeId,
                SittingDate = DateOnly.FromDateTime(DateTime.Today.AddDays(4)),
                StartTime = new TimeOnly(17, 0),
                EndTime = new TimeOnly(22, 0),
                Capacity = 50,
                IsClosed = true
            };
            context.Sittings.AddRange(openSitting, closedSitting);
            await context.SaveChangesAsync();

            return new SeedData(staff, member, otherMember, dinner, openSitting, closedSitting);
        }

        // A valid reservation for the given sitting (passes every data annotation)
        protected static Reservation ValidReservation(int sittingId) => new()
        {
            SittingId = sittingId,
            ClientFirstName = "Jane",
            ClientLastName = "Citizen",
            ClientEmail = "jane@example.com",
            ClientPhoneNumber = "0412345678",
            StartTime = new TimeOnly(18, 0),
            EndTime = new TimeOnly(19, 30),
            Duration = 90,
            GuestCount = 4,
            Source = Reservation.ReservationSource.Web
        };

        // Gives a controller a signed-in user (or anonymous when userId is null),
        // TempData, and a real validator so TryValidateModel works outside the web host.
        protected static T WithUser<T>(T controller, string? userId, params string[] roles) where T : Controller
        {
            var claims = new List<Claim>();
            if (userId != null)
            {
                claims.Add(new Claim(ClaimTypes.NameIdentifier, userId));
                claims.AddRange(roles.Select(r => new Claim(ClaimTypes.Role, r)));
            }
            var identity = userId == null ? new ClaimsIdentity() : new ClaimsIdentity(claims, "TestAuth");

            var httpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) };
            controller.ControllerContext = new ControllerContext { HttpContext = httpContext };
            controller.TempData = new TempDataDictionary(httpContext, new NullTempDataProvider());
            controller.ObjectValidator = new DataAnnotationsObjectValidator();
            return controller;
        }

        // Runs data annotations (and IValidatableObject) the same way MVC model validation does
        protected static List<ValidationResult> Validate(object model)
        {
            var results = new List<ValidationResult>();
            Validator.TryValidateObject(model, new ValidationContext(model), results, validateAllProperties: true);
            return results;
        }

        protected sealed record SeedData(
            Staff Staff, Member Member, Member OtherMember, SittingType SittingType,
            Sitting OpenSitting, Sitting ClosedSitting);

        private sealed class NullTempDataProvider : ITempDataProvider
        {
            public IDictionary<string, object> LoadTempData(HttpContext context) => new Dictionary<string, object>();
            public void SaveTempData(HttpContext context, IDictionary<string, object> values) { }
        }

        // Minimal IObjectModelValidator: copies DataAnnotations errors into ModelState
        private sealed class DataAnnotationsObjectValidator : IObjectModelValidator
        {
            public void Validate(Microsoft.AspNetCore.Mvc.ActionContext actionContext, ValidationStateDictionary? validationState, string prefix, object? model)
            {
                if (model == null) return;
                foreach (var result in BeanSceneTestBase.Validate(model))
                {
                    var members = result.MemberNames.Any() ? result.MemberNames : new[] { string.Empty };
                    foreach (var member in members)
                        actionContext.ModelState.AddModelError(member, result.ErrorMessage ?? "Invalid");
                }
            }
        }
    }
}
