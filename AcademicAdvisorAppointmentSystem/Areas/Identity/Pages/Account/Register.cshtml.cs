
using AcademicAdvisorAppointmentSystem.Data;
using AcademicAdvisorAppointmentSystem.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace AcademicAdvisorAppointmentSystem.Areas.Identity.Pages.Account
{
    public class RegisterModel : PageModel
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly ApplicationDbContext _context;

        public RegisterModel(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            ApplicationDbContext context)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _context = context;
        }

        [BindProperty]
        public InputModel Input { get; set; } = new();

        // Veritabanındaki bölümleri kayıt ekranına taşır.
        public List<Department> Departments { get; set; } = new();

        public class InputModel
        {
            [Required(ErrorMessage = "Ad zorunludur.")]
            public string FirstName { get; set; } = string.Empty;

            [Required(ErrorMessage = "Soyad zorunludur.")]
            public string LastName { get; set; } = string.Empty;

            [Required(ErrorMessage = "E-posta zorunludur.")]
            [EmailAddress(ErrorMessage = "Geçerli bir e-posta giriniz.")]
            public string Email { get; set; } = string.Empty;

            [Required(ErrorMessage = "Şifre zorunludur.")]
            [DataType(DataType.Password)]
            public string Password { get; set; } = string.Empty;

            [Required(ErrorMessage = "Şifre tekrarı zorunludur.")]
            [DataType(DataType.Password)]
            [Compare("Password", ErrorMessage = "Şifreler eşleşmiyor.")]
            public string ConfirmPassword { get; set; } = string.Empty;

            [Required(ErrorMessage = "Lütfen bölümünüzü seçiniz.")]
            public int? DepartmentId { get; set; }
        }

        private async Task LoadDepartmentsAsync()
        {
            Departments = await _context.Departments
                .Include(d => d.Faculty)
                .OrderBy(d => d.Faculty.Name)
                .ThenBy(d => d.Name)
                .ToListAsync();
        }

        public async Task OnGetAsync()
        {
            await LoadDepartmentsAsync();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            await LoadDepartmentsAsync();

            if (!ModelState.IsValid)
                return Page();

            var departmentId = Input.DepartmentId;

            if (!departmentId.HasValue)
            {
                ModelState.AddModelError(
                    "Input.DepartmentId",
                    "Lütfen bir bölüm seçiniz.");

                return Page();
            }

            bool departmentExists = await _context.Departments
                .AnyAsync(d => d.Id == departmentId.Value);

            if (!departmentExists)
            {
                ModelState.AddModelError(
                    "Input.DepartmentId",
                    "Seçilen bölüm bulunamadı.");

                return Page();
            }

            var user = new ApplicationUser
            {
                UserName = Input.Email,
                Email = Input.Email,
                FirstName = Input.FirstName,
                LastName = Input.LastName
            };

            var result = await _userManager.CreateAsync(
                user, Input.Password);

            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                    ModelState.AddModelError(string.Empty, error.Description);

                return Page();
            }

            var roleResult = await _userManager.AddToRoleAsync(
                user, "Student");

            if (!roleResult.Succeeded)
            {
                await _userManager.DeleteAsync(user);

                foreach (var error in roleResult.Errors)
                    ModelState.AddModelError(string.Empty, error.Description);

                return Page();
            }

            var student = new Student
            {
                ApplicationUserId = user.Id,
                DepartmentId = departmentId.Value
            };

            _context.Students.Add(student);
            await _context.SaveChangesAsync();

            TempData["RegisterSuccess"] = "Kaydınız başarıyla oluşturuldu. Sisteme giriş yapmak için lütfen oturum açınız.";

            return RedirectToPage("./Login");
        }
    }
}
