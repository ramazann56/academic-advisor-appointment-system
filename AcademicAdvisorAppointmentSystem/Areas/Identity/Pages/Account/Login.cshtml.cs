
using AcademicAdvisorAppointmentSystem.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.ComponentModel.DataAnnotations;

namespace AcademicAdvisorAppointmentSystem.Areas.Identity.Pages.Account
{
    public class LoginModel : PageModel
    {
        private readonly SignInManager<ApplicationUser> _signInManager;

        public LoginModel(SignInManager<ApplicationUser> signInManager)
        {
            _signInManager = signInManager;
        }

        [BindProperty]
        public InputModel Input { get; set; } = new();

        [BindProperty(SupportsGet = true)]
        public string? ReturnUrl { get; set; }

        public class InputModel
        {
            [Required(ErrorMessage = "E-posta alanı zorunludur.")]
            [EmailAddress(ErrorMessage = "Geçerli bir e-posta giriniz.")]
            public string Email { get; set; } = "";

            [Required(ErrorMessage = "Şifre alanı zorunludur.")]
            [DataType(DataType.Password)]
            public string Password { get; set; } = "";

            public bool RememberMe { get; set; }
        }

        public void OnGet()
        {
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
            {
                return Page();
            }

            var result = await _signInManager.PasswordSignInAsync(
                Input.Email,
                Input.Password,
                Input.RememberMe,
                lockoutOnFailure: false);

            if (result.Succeeded)
            {
                if (!string.IsNullOrEmpty(ReturnUrl) && Url.IsLocalUrl(ReturnUrl))
                {
                    return LocalRedirect(ReturnUrl);
                }

                var loggedInUser = await _signInManager.UserManager.FindByEmailAsync(Input.Email);

                if (loggedInUser != null &&
    await _signInManager.UserManager.IsInRoleAsync(loggedInUser, "SuperAdmin"))
                {
                    return RedirectToAction("Index", "SuperAdmin");
                }

                if (loggedInUser != null &&
                    await _signInManager.UserManager.IsInRoleAsync(loggedInUser, "DepartmentAdmin"))
                {
                    return RedirectToAction("Index", "DepartmentAdmin");
                }

                if (loggedInUser != null &&
                    await _signInManager.UserManager.IsInRoleAsync(loggedInUser, "Admin"))
                {
                    return RedirectToAction("Index", "Admin");
                }

                if (loggedInUser != null &&
                    await _signInManager.UserManager.IsInRoleAsync(loggedInUser, "Advisor"))
                {
                    return RedirectToAction("Index", "Advisor");
                }

                return RedirectToAction("Advisors", "Student");
            }

            ModelState.AddModelError(string.Empty, "E-posta veya şifre hatalı.");
            return Page();
        }
    }
        }
    

