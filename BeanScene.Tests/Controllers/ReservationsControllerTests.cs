using BeanScene.Models;
using BeanScene.Tests.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using static BeanScene.Models.Reservation;

namespace BeanScene.Tests.Controllers
{
    /// <summary>
    /// CRUD, transaction and business-logic tests for ReservationsController
    /// through the EF Core ORM (in-memory provider).
    /// </summary>
    public class ReservationsControllerTests : BeanSceneTestBase
    {
        [Fact(DisplayName = "UT-08 Reservations Create: saved as Pending with duration from start/end time")]
        public async Task Create_Valid_SavesPendingReservation()
        {
            using var context = CreateContext();
            var seed = await SeedAsync(context);
            var controller = WithUser(new ReservationsController(context), StaffUserId, "Staff");
            var reservation = ValidReservation(seed.OpenSitting.SittingId);
            reservation.EndTime = new TimeOnly(20, 0); // 18:00 to 20:00
            reservation.Status = ReservationStatus.Confirmed; // should be forced back to Pending

            var result = await controller.Create(reservation);

            var redirect = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal(nameof(ReservationsController.Index), redirect.ActionName);
            var saved = await context.Reservations.SingleAsync();
            Assert.Equal(ReservationStatus.Pending, saved.Status);
            Assert.Equal(120, saved.Duration);
        }

        [Fact(DisplayName = "UT-09 Reservations Create: a closed sitting is rejected and nothing is saved")]
        public async Task Create_ClosedSitting_NotSaved()
        {
            using var context = CreateContext();
            var seed = await SeedAsync(context);
            var controller = WithUser(new ReservationsController(context), StaffUserId, "Staff");

            var result = await controller.Create(ValidReservation(seed.ClosedSitting.SittingId));

            Assert.IsType<ViewResult>(result);
            Assert.True(controller.ModelState.ContainsKey("SittingId"));
            Assert.Empty(context.Reservations);
        }

        [Fact(DisplayName = "UT-10 Reservations Index: search by surname returns the matching reservation")]
        public async Task Index_SearchBySurname()
        {
            using var context = CreateContext();
            var seed = await SeedAsync(context);
            var smith = ValidReservation(seed.OpenSitting.SittingId);
            smith.ClientLastName = "Smith";
            var jones = ValidReservation(seed.OpenSitting.SittingId);
            jones.ClientLastName = "Jones";
            context.Reservations.AddRange(smith, jones);
            await context.SaveChangesAsync();
            var controller = WithUser(new ReservationsController(context), StaffUserId, "Staff");

            var view = Assert.IsType<ViewResult>(await controller.Index("Smith"));

            var model = Assert.IsAssignableFrom<IEnumerable<Reservation>>(view.Model);
            Assert.Equal("Smith", Assert.Single(model).ClientLastName);
        }

        [Fact(DisplayName = "UT-11 Reservations UpdateStatus: a valid status is saved, an invalid one is rejected")]
        public async Task UpdateStatus_ChangesLifecycleStatus()
        {
            using var context = CreateContext();
            var seed = await SeedAsync(context);
            var reservation = ValidReservation(seed.OpenSitting.SittingId);
            context.Reservations.Add(reservation);
            await context.SaveChangesAsync();
            var controller = WithUser(new ReservationsController(context), StaffUserId, "Staff");

            Assert.IsType<RedirectToActionResult>(await controller.UpdateStatus(reservation.ReservationId, "Seated", null));
            Assert.Equal(ReservationStatus.Seated, (await context.Reservations.FindAsync(reservation.ReservationId))!.Status);

            Assert.IsType<BadRequestObjectResult>(await controller.UpdateStatus(reservation.ReservationId, "Eaten", null));
        }

        [Fact(DisplayName = "UT-12 Reservations Delete: the reservation is removed from the database")]
        public async Task DeleteConfirmed_RemovesRecord()
        {
            using var context = CreateContext();
            var seed = await SeedAsync(context);
            var reservation = ValidReservation(seed.OpenSitting.SittingId);
            context.Reservations.Add(reservation);
            await context.SaveChangesAsync();
            var controller = WithUser(new ReservationsController(context), StaffUserId, "Staff");

            await controller.DeleteConfirmed(reservation.ReservationId);

            Assert.Empty(context.Reservations);
        }
    }
}
