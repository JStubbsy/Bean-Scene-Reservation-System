using System.ComponentModel;

namespace BeanScene.Models
{
    // Not stored in the database
    public class SourceReport
    {
        public Reservation.ReservationSource Source { get; set; }

        [DisplayName("Reservations")]
        public int ReservationCount { get; set; }

        [DisplayName("Total guests")]
        public int GuestCount { get; set; }

        [DisplayName("Percentage of reservations")]
        public double Percentage { get; set; }
    }
}
