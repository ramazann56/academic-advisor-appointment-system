
using System.ComponentModel.DataAnnotations;

namespace AcademicAdvisorAppointmentSystem.Models
{
    public class Faculty
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Fakülte adı zorunludur.")]
        [StringLength(150)]
        public string Name { get; set; } = string.Empty;

        public ICollection<Department> Departments { get; set; }
            = new List<Department>();
    }
}
