
using System.ComponentModel.DataAnnotations;

namespace AcademicAdvisorAppointmentSystem.Models
{
    public class Appointment
    {
        public int Id { get; set; }

        [Required]
        public int StudentId { get; set; }

        public Student Student { get; set; } = null!;

        [Required]
        public int AdvisorId { get; set; }

        public Advisor Advisor { get; set; } = null!;

        [Required]
        public int AvailabilityId { get; set; }

        public Availability Availability { get; set; } = null!;

        [Required]
        public DateTime AppointmentDate { get; set; }

        public string? Description { get; set; }

        public AppointmentStatus Status { get; set; } = AppointmentStatus.Pending;
    }

    public enum AppointmentStatus
    {
        Pending,
        Approved,
        Rejected,
        Cancelled
    }
}
