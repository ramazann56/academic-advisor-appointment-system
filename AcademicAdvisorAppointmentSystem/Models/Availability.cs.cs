
using System.ComponentModel.DataAnnotations;

namespace AcademicAdvisorAppointmentSystem.Models
{
    public class Availability
    {
        public int Id { get; set; }

        [Required]
        public int AdvisorId { get; set; }

        public Advisor Advisor { get; set; } = null!;

        [Required]
        public DateTime StartTime { get; set; }

        [Required]
        public DateTime EndTime { get; set; }

        public bool IsActive { get; set; } = true;
    }
}
