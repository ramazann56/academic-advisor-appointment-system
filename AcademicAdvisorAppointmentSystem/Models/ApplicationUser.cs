
using Microsoft.AspNetCore.Identity;

namespace AcademicAdvisorAppointmentSystem.Models
{
    public class ApplicationUser : IdentityUser
    {
        public string FirstName { get; set; } = string.Empty;

        public string LastName { get; set; } = string.Empty;

        public string? StudentNumber { get; set; }
    }
}
