using AcademicAdvisorAppointmentSystem.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.ComponentModel.DataAnnotations;

namespace AcademicAdvisorAppointmentSystem.Areas.Identity.Pages.Account
{
    public class ResetPasswordModel : PageModel
    {
        private readonly UserManager<ApplicationUser> _userManager;

        public ResetPasswordModel(UserManager<ApplicationUser> userManager)
        {
            _userManager = userManager;
        }

        [BindProperty]
        public InputModel Input { get; set; } = new();

        public class InputModel
        {
            [Required]
            [EmailAddress]
            public string Email { get; set; } = "";

            [Required]
            public string Code { get; set; } = "";

            [Required(ErrorMessage = "Yeni şifre zorunludur.")]
            [StringLength(100, MinimumLength = 8,
                ErrorMessage = "Şifre en az 8 karakter olmalıdır.")]
            [DataType(DataType.Password)]
            public string Password { get; set; } = "";

            [Required(ErrorMessage = "Şifre tekrarı zorunludur.")]
            [DataType(DataType.Password)]
            [Compare("Password",
                ErrorMessage = "Şifreler birbiriyle eşleşmiyor.")]
            public string ConfirmPassword { get; set; } = "";
        }

        public IActionResult OnGet(string? email, string? code)
        {
            if (string.IsNullOrWhiteSpace(email) ||
                string.IsNullOrWhiteSpace(code))
            {
                return RedirectToPage("./Login");
            }

            Input.Email = email;
            Input.Code = code;

            return Page();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
            {
                return Page();
            }

            var user = await _userManager.FindByEmailAsync(Input.Email);

            if (user == null)
            {
                ModelState.AddModelError(string.Empty,
                    "Şifre sıfırlama bağlantısı geçersiz veya süresi dolmuş.");
                return Page();
            }

            var result = await _userManager.ResetPasswordAsync(
                user,
                Input.Code,
                Input.Password);

            if (result.Succeeded)
            {
                return RedirectToPage("./ResetPasswordConfirmation");
            }

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            return Page();
        }
    }
}