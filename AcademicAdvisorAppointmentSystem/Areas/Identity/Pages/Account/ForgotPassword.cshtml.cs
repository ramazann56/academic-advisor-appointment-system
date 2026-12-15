
using AcademicAdvisorAppointmentSystem.Models;
using AcademicAdvisorAppointmentSystem.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.ComponentModel.DataAnnotations;
using System.Text.Encodings.Web;

namespace AcademicAdvisorAppointmentSystem.Areas.Identity.Pages.Account
{
    public class ForgotPasswordModel : PageModel
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IEmailSender _emailSender;

        public ForgotPasswordModel(
            UserManager<ApplicationUser> userManager,
            IEmailSender emailSender)
        {
            _userManager = userManager;
            _emailSender = emailSender;
        }

        [BindProperty]
        public InputModel Input { get; set; } = new();

        public class InputModel
        {
            [Required(ErrorMessage = "E-posta adresi zorunludur.")]
            [EmailAddress(ErrorMessage = "Geçerli bir e-posta giriniz.")]
            public string Email { get; set; } = "";
        }

        public void OnGet()
        {
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
            {
                foreach (var error in ModelState.Values.SelectMany(v => v.Errors))
                {
                    Console.WriteLine("ŞİFRE SIFIRLAMA DOĞRULAMA HATASI: " + error.ErrorMessage);
                }

                return Page();
            }

            Console.WriteLine("ŞİFRE SIFIRLAMA: FORM DOĞRULAMASI BAŞARILI.");

            var user = await _userManager.FindByEmailAsync(Input.Email);

            if (user != null)
            {
                var token = await _userManager.GeneratePasswordResetTokenAsync(user);

                var callbackUrl = Url.Page(
                    "/Account/ResetPassword",
                    pageHandler: null,
                    values: new { area = "Identity", email = Input.Email, code = token },
                    protocol: Request.Scheme);

                if (callbackUrl != null)
                {
                    var safeUrl = HtmlEncoder.Default.Encode(callbackUrl);

                    var body = $"""
                        <h2>Şifre Sıfırlama</h2>
                        <p>Şifrenizi yenilemek için aşağıdaki bağlantıya tıklayın:</p>
                        <p><a href="{safeUrl}">Şifremi Sıfırla</a></p>
                        <p>Bu isteği siz yapmadıysanız bu e-postayı dikkate almayın.</p>
                        """;

                    await _emailSender.SendEmailAsync(
                        Input.Email,
                        "Şifre Sıfırlama",
                        body);
                }
            }

            return RedirectToPage("./ForgotPasswordConfirmation");
        }
    }
}
