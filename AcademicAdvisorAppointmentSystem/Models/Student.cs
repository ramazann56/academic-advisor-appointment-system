using System.ComponentModel.DataAnnotations;

namespace AcademicAdvisorAppointmentSystem.Models
{
    public class Student
    {
        public int Id { get; set; }

        [Required]
        public string ApplicationUserId { get; set; } = string.Empty;

        public ApplicationUser ApplicationUser { get; set; } = null!;

        // Öğrencinin bağlı olduğu bölüm
        public int? DepartmentId { get; set; }

        public Department? Department { get; set; }

        // Öğrencinin atanmış danışmanı
        public int? AdvisorId { get; set; }

        public Advisor? Advisor { get; set; }
    }
}