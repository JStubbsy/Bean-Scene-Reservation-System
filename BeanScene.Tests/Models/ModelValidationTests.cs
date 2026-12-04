using BeanScene.Models;
using BeanScene.Tests.Infrastructure;

namespace BeanScene.Tests.Models
{
    /// <summary>
    /// Unit tests for the data annotations and custom validation on the models.
    /// Test IDs match the Unit Testing table in the test plan.
    /// </summary>
    public class ModelValidationTests : BeanSceneTestBase
    {
        [Fact(DisplayName = "UT-04 Reservation: missing details and an invalid phone number are rejected")]
        public void Reservation_InvalidDetails_FailValidation()
        {
            // A valid reservation passes...
            Assert.Empty(Validate(ValidReservation(sittingId: 1)));

            // ...but missing names/email and a non-Australian phone number fail
            var reservation = ValidReservation(sittingId: 1);
            reservation.ClientFirstName = null!;
            reservation.ClientLastName = null!;
            reservation.ClientEmail = null!;
            reservation.ClientPhoneNumber = "12345";

            var failed = Validate(reservation).SelectMany(e => e.MemberNames).ToList();

            Assert.Contains(nameof(Reservation.ClientFirstName), failed);
            Assert.Contains(nameof(Reservation.ClientLastName), failed);
            Assert.Contains(nameof(Reservation.ClientEmail), failed);
            Assert.Contains(nameof(Reservation.ClientPhoneNumber), failed);
        }

        [Fact(DisplayName = "UT-05 Sitting: end time before start time is rejected")]
        public void Sitting_EndBeforeStart_FailsValidation()
        {
            var sitting = new Sitting
            {
                ScheduledBy = 1,
                SittingTypeId = 1,
                SittingDate = DateOnly.FromDateTime(DateTime.Today.AddDays(7)),
                StartTime = new TimeOnly(20, 0),
                EndTime = new TimeOnly(18, 0),
                Capacity = 50
            };

            var errors = Validate(sitting);

            Assert.Contains(errors, e => e.ErrorMessage == "End time must be after start time.");
        }
    }
}
