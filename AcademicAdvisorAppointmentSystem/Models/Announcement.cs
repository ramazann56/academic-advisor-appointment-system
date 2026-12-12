using System.ComponentModel.DataAnnotations;

namespace AcademicAdvisorAppointmentSystem.Models
{
    public class Announcement
    {
        public int Id { get; set; }

        [Required]
        [StringLength(150)]
        public string Title { get; set; } = string.Empty;

        [Required]
        public string Content { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public int AdvisorId { get; set; }

        public Advisor? Advisor { get; set; }

        // 0: Bölümdeki tüm öğrenciler
        // 1: Onaylanmış randevusu bulunan öğrenciler
        public int Audience { get; set; } = 0;
    }
}