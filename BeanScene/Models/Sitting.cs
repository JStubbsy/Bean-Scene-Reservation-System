using Microsoft.EntityFrameworkCore;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BeanScene.Models
{
    public class Sitting : IValidatableObject
    {
        [Key]
        [DisplayName("Sitting")]
        public int SittingId { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Please select a manager.")]
        [ForeignKey(nameof(ScheduledByStaff))]
        public int ScheduledBy { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Please select a sitting type or create a new sitting type.")]
        [ForeignKey(nameof(SittingType))]
        public int SittingTypeId { get; set; }

        [Required]
        [DataType(DataType.Date)]
        public DateOnly SittingDate { get; set; }

        [Required]
        [DataType(DataType.Time)]
        public TimeOnly StartTime { get; set; }

        [Required]
        [DataType(DataType.Time)]
        public TimeOnly EndTime { get; set; }

        [Required]
        [Range(1, 100, ErrorMessage = "Capacity must be between 1 and 100.")]
        public int Capacity { get; set; }
        public bool IsClosed { get; set; }

        [DeleteBehavior(DeleteBehavior.Restrict)]  // Stop cascade delete
        public SittingType? SittingType { get; set; }

        [DeleteBehavior(DeleteBehavior.Restrict)]
        public Staff? ScheduledByStaff { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (EndTime <= StartTime)
            {
                yield return new ValidationResult(
                    "End time must be after start time.",
                    new[] { nameof(EndTime) });
            }

            if (SittingDate < DateOnly.FromDateTime(DateTime.Today))
            {
                yield return new ValidationResult(
                    "Sitting date cannot be in the past.",
                    new[] { nameof(SittingDate) });
            }
        }

        // Navigation Property
        public ICollection<Reservation>? Reservations { get; set; }
    }
}
