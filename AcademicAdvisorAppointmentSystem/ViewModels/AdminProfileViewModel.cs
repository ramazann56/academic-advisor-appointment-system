
using System.ComponentModel.DataAnnotations;

namespace AcademicAdvisorAppointmentSystem.ViewModels
{
    public class AdminProfileViewModel
    {
        [Required(ErrorMessage = "Ad alanı zorunludur.")]
        public string FirstName { get; set; } = "";

        [Required(ErrorMessage = "Soyad alanı zorunludur.")]
        public string LastName { get; set; } = "";

        [Required(ErrorMessage = "E-posta alanı zorunludur.")]
        [EmailAddress(ErrorMessage = "Geçerli bir e-posta giriniz.")]
        public string Email { get; set; } = "";

        [DataType(DataType.Password)]
        public string? CurrentPassword { get; set; }

        [DataType(DataType.Password)]
        public string? NewPassword { get; set; }

        [DataType(DataType.Password)]
        [Compare("NewPassword", ErrorMessage = "Yeni şifreler eşleşmiyor.")]
        public string? ConfirmNewPassword { get; set; }
    }
}
