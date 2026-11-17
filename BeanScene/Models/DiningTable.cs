using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BeanScene.Models
{
    public class DiningTable
    {
        [Key]
        [StringLength(3)]
        public string TableId { get; set; }

        [ForeignKey(nameof(Area))]
        public int AreaId { get; set; }

        // Navigation Proptery
        public Area Area { get; set; }

        // public ICollection<ReservationTable> ReservationTables { get; set; }
    }
}
