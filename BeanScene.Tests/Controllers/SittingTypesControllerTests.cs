using BeanScene.Models;
using BeanScene.Tests.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BeanScene.Tests.Controllers
{
    /// <summary>
    /// CRUD test for SittingTypesController through the EF Core ORM (in-memory provider).
    /// </summary>
    public class SittingTypesControllerTests : BeanSceneTestBase
    {
        [Fact(DisplayName = "UT-06 SittingTypes Create: a valid sitting type is saved to the database")]
        public async Task Create_Valid_SavesAndRedirects()
        {
            using var context = CreateContext();
            var controller = WithUser(new SittingTypesController(context), StaffUserId, "Manager");

            var result = await controller.Create(new SittingType { Name = "Breakfast" });

            var redirect = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal(nameof(SittingTypesController.Index), redirect.ActionName);
            Assert.True(await context.SittingTypes.AnyAsync(t => t.Name == "Breakfast"));
        }
    }
}
