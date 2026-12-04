using BeanScene.Models;
using BeanScene.Tests.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BeanScene.Tests.Controllers
{
    /// <summary>
    /// CRUD test for SittingsController through the EF Core ORM (in-memory provider).
    /// </summary>
    public class SittingsControllerTests : BeanSceneTestBase
    {
        [Fact(DisplayName = "UT-07 Sittings Edit: closing a sitting and changing capacity is saved")]
        public async Task Edit_Valid_UpdatesRecord()
        {
            using var context = CreateContext();
            var seed = await SeedAsync(context);
            context.ChangeTracker.Clear(); // the form posts a detached copy, like a real request
            var controller = WithUser(new SittingsController(context), StaffUserId, "Manager");
            var edited = new Sitting
            {
                SittingId = seed.OpenSitting.SittingId,
                ScheduledBy = seed.Staff.StaffId,
                SittingTypeId = seed.SittingType.SittingTypeId,
                SittingDate = seed.OpenSitting.SittingDate,
                StartTime = seed.OpenSitting.StartTime,
                EndTime = seed.OpenSitting.EndTime,
                Capacity = 20,
                IsClosed = true
            };

            var result = await controller.Edit(edited.SittingId, edited);

            Assert.IsType<RedirectToActionResult>(result);
            var saved = await context.Sittings.AsNoTracking().SingleAsync(s => s.SittingId == edited.SittingId);
            Assert.Equal(20, saved.Capacity);
            Assert.True(saved.IsClosed);
        }
    }
}
