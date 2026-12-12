
using AcademicAdvisorAppointmentSystem.Data;
using AcademicAdvisorAppointmentSystem.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.ComponentModel.DataAnnotations;

namespace AcademicAdvisorAppointmentSystem.Areas.Identity.Pages.Account
{
    public class RequestAcademicStructureModel : PageModel
    {
        private readonly ApplicationDbContext _context;

        public RequestAcademicStructureModel(ApplicationDbContext context)
        {
            _context = context;
        }

        [BindProperty]
        public InputModel Input { get; set; } = new();

        public class InputModel
        {
            [Required(ErrorMessage = "Ad zorunludur.")]
            public string FirstName { get; set; } = string.Empty;

            [Required(ErrorMessage = "Soyad zorunludur.")]
            public string LastName { get; set; } = string.Empty;

            [Required(ErrorMessage = "E-posta zorunludur.")]
            [EmailAddress(ErrorMessage = "Geçerli bir e-posta giriniz.")]
            public string Email { get; set; } = string.Empty;

            [Required(ErrorMessage = "Fakülte adı zorunludur.")]
            [StringLength(150)]
            public string FacultyName { get; set; } = string.Empty;

            [Required(ErrorMessage = "Bölüm adı zorunludur.")]
            [StringLength(150)]
            public string DepartmentName { get; set; } = string.Empty;
        }

        public void OnGet()
        {
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
                return Page();

            var request = new AcademicStructureRequest
            {
                FirstName = Input.FirstName.Trim(),
                LastName = Input.LastName.Trim(),
                Email = Input.Email.Trim(),
                FacultyName = Input.FacultyName.Trim(),
                DepartmentName = Input.DepartmentName.Trim()
            };

            _context.AcademicStructureRequests.Add(request);
            await _context.SaveChangesAsync();

            TempData["RequestSuccess"] =
                "Başvurunuz yöneticiye iletildi. Onaylandığında kayıt işleminizi tamamlayabilirsiniz.";

            return RedirectToPage("./Register");
        }
    }
}
