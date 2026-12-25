
using System.ComponentModel.DataAnnotations;

namespace AcademicAdvisorAppointmentSystem.Models
{
    public class Advisor
    {
        public int Id { get; set; }

        [Required]
        public string ApplicationUserId { get; set; } = string.Empty;

        public ApplicationUser ApplicationUser { get; set; } = null!;

        // Eski danışman kayıtlarını korumak için şimdilik tutuluyor.
        public string? Department { get; set; }

        // Yeni dinamik bölüm ilişkisi.
        public int? DepartmentId { get; set; }

        public Department? DepartmentInfo { get; set; }

        public string? OfficeLocation { get; set; }

        public DateTime? LastDailyScheduleEmailSentDate { get; set; }
        public ICollection<Announcement> Announcements { get; set; } = new List<Announcement>();
    }
}