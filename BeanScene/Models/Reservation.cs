using Microsoft.EntityFrameworkCore;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BeanScene.Models
{
    public class Reservation
    {
        [Key]
        public int ReservationId { get; set; }
        public int? MemberNo { get; set; }
        public int? CapturedBy { get; set; }
        public int SittingId { get; set; }

        [Required(ErrorMessage = "First name is required.")]
        [StringLength(50)]
        [DisplayName("First name")]
        public string ClientFirstName { get; set; }

        [Required(ErrorMessage = "Last name is required.")]
        [StringLength(50)]
        [DisplayName("Last name")]
        public string ClientLastName { get; set; }

        [NotMapped]
        [DisplayName("Full Name")]
        public string FullName { get => $"{ClientFirstName?.Trim()} {ClientLastName?.Trim()}"; }

        [Required, EmailAddress, StringLength(100)]
        [DisplayName("Email")]
        public string ClientEmail { get; set; }

        [Required, Phone, StringLength(20)]
        [RegularExpression(@"^(?:\+?61|0)[2-478](?:[ -]?\d){8}$", ErrorMessage = "Please enter a valid Australian Phone Number, e.g. 04 or +61")]
        [DisplayName("Phone Number")]
        public string ClientPhoneNumber { get; set; }

        [Required]
        [DataType(DataType.Time)]
        [DisplayName("Start time")]
        public TimeOnly StartTime { get; set; }

        private TimeOnly? _endTime;

        [NotMapped]
        [DataType(DataType.Time)]
        [DisplayName("End time")]
        public TimeOnly EndTime
        {
            get => _endTime ?? StartTime.AddMinutes(Duration);
            set => _endTime = value;
        }

        [Range(30, 300, ErrorMessage = "Duration must be 30 to 300 minutes (5 hours).")]
        public int Duration { get; set; } = 90;

        [Range(1, 40, ErrorMessage = "Guest count must be between 1 and 40.")]
        [DisplayName("Guests")]
        public int GuestCount { get; set; }

        public ReservationSource Source { get; set; }

        public enum ReservationSource
        {
            Web,
            InPerson,
            Email,
            Phone,
        }

        [DisplayName("Status")]
        public ReservationStatus Status { get; set; }

        public enum ReservationStatus
        {
            Pending = 0,
            Confirmed = 1,
            Seated = 2,
            Completed = 3,
            Cancelled = 4,
        }

        [StringLength(500)]
        public string? Notes { get; set; }

        // Navigation properties
        [DeleteBehavior(DeleteBehavior.Restrict)]
        public Sitting? Sitting { get; set; }

        [DeleteBehavior(DeleteBehavior.SetNull)]
        [ForeignKey(nameof(MemberNo))]
        public Member? Member { get; set; }

        [DeleteBehavior(DeleteBehavior.SetNull)]
        [ForeignKey(nameof(CapturedBy))]
        public Staff? Staff { get; set; }

        // Many to many between Reservation and DiningTable
        [DisplayName("Assigned Table")]
        public ICollection<DiningTable> DiningTables { get; set; } = [];
    }
}
