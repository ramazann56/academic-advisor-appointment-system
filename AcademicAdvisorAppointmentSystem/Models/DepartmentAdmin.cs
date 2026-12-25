
using System.ComponentModel.DataAnnotations;

namespace AcademicAdvisorAppointmentSystem.Models
{
    public class DepartmentAdmin
    {
        public int Id { get; set; }

        [Required]
        public string ApplicationUserId { get; set; } = string.Empty;

        public ApplicationUser ApplicationUser { get; set; } = null!;

        [Required]
        public int DepartmentId { get; set; }

        public Department Department { get; set; } = null!;
    }
}

