using AcademicAdvisorAppointmentSystem.ViewModels;
using AcademicAdvisorAppointmentSystem.Data;
using AcademicAdvisorAppointmentSystem.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AcademicAdvisorAppointmentSystem.Controllers
{
    [Authorize(Roles = "SuperAdmin")]
    public class SuperAdminController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public SuperAdminController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            ViewBag.FacultyCount = await _context.Faculties.CountAsync();
            ViewBag.DepartmentCount = await _context.Departments.CountAsync();
            ViewBag.DepartmentAdminCount = await _context.DepartmentAdmins.CountAsync();

            return View();
        }

        [HttpGet]
        public async Task<IActionResult> ManageAcademicStructure()
        {
            ViewBag.Faculties = await _context.Faculties
                .OrderBy(f => f.Name)
                .ToListAsync();

            ViewBag.Departments = await _context.Departments
                .Include(d => d.Faculty)
                .OrderBy(d => d.Faculty.Name)
                .ThenBy(d => d.Name)
                .ToListAsync();

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateFaculty(string name)
        {
            name = name?.Trim() ?? "";

            if (string.IsNullOrWhiteSpace(name))
            {
                TempData["ErrorMessage"] = "Fakülte adı boş olamaz.";
                return RedirectToAction(nameof(ManageAcademicStructure));
            }

            bool exists = await _context.Faculties
                .AnyAsync(f => f.Name == name);

            if (exists)
            {
                TempData["ErrorMessage"] = "Bu fakülte zaten kayıtlı.";
                return RedirectToAction(nameof(ManageAcademicStructure));
            }

            _context.Faculties.Add(new Faculty { Name = name });
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Fakülte başarıyla eklendi.";

            return RedirectToAction(nameof(ManageAcademicStructure));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateDepartment(string name, int facultyId)
        {
            name = name?.Trim() ?? "";

            if (string.IsNullOrWhiteSpace(name))
            {
                TempData["ErrorMessage"] = "Bölüm adı boş olamaz.";
                return RedirectToAction(nameof(ManageAcademicStructure));
            }

            bool facultyExists = await _context.Faculties
                .AnyAsync(f => f.Id == facultyId);

            if (!facultyExists)
            {
                TempData["ErrorMessage"] = "Seçilen fakülte bulunamadı.";
                return RedirectToAction(nameof(ManageAcademicStructure));
            }

            bool departmentExists = await _context.Departments
                .AnyAsync(d => d.FacultyId == facultyId && d.Name == name);

            if (departmentExists)
            {
                TempData["ErrorMessage"] = "Bu bölüm seçilen fakültede zaten kayıtlı.";
                return RedirectToAction(nameof(ManageAcademicStructure));
            }

            _context.Departments.Add(new Department
            {
                Name = name,
                FacultyId = facultyId
            });

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Bölüm başarıyla eklendi.";

            return RedirectToAction(nameof(ManageAcademicStructure));
        }
    
    [HttpGet]
        public async Task<IActionResult> CreateDepartmentAdmin()
        {
            ViewBag.Departments = await _context.Departments
                .Include(d => d.Faculty)
                .Where(d => !_context.DepartmentAdmins
                    .Any(da => da.DepartmentId == d.Id))
                .OrderBy(d => d.Faculty.Name)
                .ThenBy(d => d.Name)
                .ToListAsync();

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateDepartmentAdmin(
            CreateDepartmentAdminViewModel model)
        {
            bool departmentAvailable = await _context.Departments
                .AnyAsync(d => d.Id == model.DepartmentId &&
                    !_context.DepartmentAdmins
                        .Any(da => da.DepartmentId == d.Id));

            if (!departmentAvailable)
            {
                ModelState.AddModelError(
                    "DepartmentId",
                    "Bölüm bulunamadı veya başka bir yöneticiye atanmış.");
            }

            if (!ModelState.IsValid)
            {
                ViewBag.Departments = await _context.Departments
                    .Include(d => d.Faculty)
                    .Where(d => !_context.DepartmentAdmins
                        .Any(da => da.DepartmentId == d.Id))
                    .OrderBy(d => d.Faculty.Name)
                    .ThenBy(d => d.Name)
                    .ToListAsync();

                return View(model);
            }

            var user = new ApplicationUser
            {
                UserName = model.Email.Trim(),
                Email = model.Email.Trim(),
                FirstName = model.FirstName.Trim(),
                LastName = model.LastName.Trim()
            };

            var result = await _userManager.CreateAsync(user, model.Password);

            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                    ModelState.AddModelError(string.Empty, error.Description);

                ViewBag.Departments = await _context.Departments
                    .Include(d => d.Faculty)
                    .Where(d => !_context.DepartmentAdmins
                        .Any(da => da.DepartmentId == d.Id))
                    .OrderBy(d => d.Faculty.Name)
                    .ThenBy(d => d.Name)
                    .ToListAsync();

                return View(model);
            }

            var roleResult = await _userManager.AddToRoleAsync(
                user, "DepartmentAdmin");

            if (!roleResult.Succeeded)
            {
                await _userManager.DeleteAsync(user);

                foreach (var error in roleResult.Errors)
                    ModelState.AddModelError(string.Empty, error.Description);

                ViewBag.Departments = await _context.Departments
                    .Include(d => d.Faculty)
                    .Where(d => !_context.DepartmentAdmins
                        .Any(da => da.DepartmentId == d.Id))
                    .OrderBy(d => d.Faculty.Name)
                    .ThenBy(d => d.Name)
                    .ToListAsync();

                return View(model);
            }

            try
            {
                _context.DepartmentAdmins.Add(new DepartmentAdmin
                {
                    ApplicationUserId = user.Id,
                    DepartmentId = model.DepartmentId
                });

                await _context.SaveChangesAsync();
            }
            catch
            {
                await _userManager.DeleteAsync(user);

                ModelState.AddModelError(
                    string.Empty,
                    "Bölüm yöneticisi kaydedilemedi. İşlem geri alındı.");

                ViewBag.Departments = await _context.Departments
                    .Include(d => d.Faculty)
                    .Where(d => !_context.DepartmentAdmins
                        .Any(da => da.DepartmentId == d.Id))
                    .OrderBy(d => d.Faculty.Name)
                    .ThenBy(d => d.Name)
                    .ToListAsync();

                return View(model);
            }

            TempData["SuccessMessage"] =
                "Bölüm yöneticisi başarıyla oluşturuldu ve bölüme atandı.";

            return RedirectToAction(nameof(Index));
        }
    }
    }