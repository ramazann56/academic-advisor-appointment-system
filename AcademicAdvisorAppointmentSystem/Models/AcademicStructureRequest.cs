
using System.ComponentModel.DataAnnotations;

namespace AcademicAdvisorAppointmentSystem.Models
{
    public class AcademicStructureRequest
    {
        public int Id { get; set; }

        [Required]
        [StringLength(100)]
        public string FirstName { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        public string LastName { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required]
        [StringLength(150)]
        public string FacultyName { get; set; } = string.Empty;

        [Required]
        [StringLength(150)]
        public string DepartmentName { get; set; } = string.Empty;

        public DateTime RequestDate { get; set; } = DateTime.Now;

        public string Status { get; set; } = "Onay Bekliyor";
    }
}
