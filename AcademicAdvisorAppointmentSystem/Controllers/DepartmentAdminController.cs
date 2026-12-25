using ClosedXML.Excel;
using AcademicAdvisorAppointmentSystem.Data;
using AcademicAdvisorAppointmentSystem.Models;
using AcademicAdvisorAppointmentSystem.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AcademicAdvisorAppointmentSystem.Controllers
{
    [Authorize(Roles = "DepartmentAdmin")]
    public class DepartmentAdminController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public DepartmentAdminController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        private async Task<DepartmentAdmin?> GetCurrentDepartmentAdmin()
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return null;

            return await _context.DepartmentAdmins
                .Include(da => da.Department)
                    .ThenInclude(d => d.Faculty)
                .FirstOrDefaultAsync(da => da.ApplicationUserId == user.Id);
        }

        public async Task<IActionResult> Index()
        {
            var departmentAdmin = await GetCurrentDepartmentAdmin();

            if (departmentAdmin == null)
                return Forbid();

            ViewBag.DepartmentName = departmentAdmin.Department.Name;
            ViewBag.FacultyName = departmentAdmin.Department.Faculty.Name;

            ViewBag.StudentCount = await _context.Students
                .CountAsync(s => s.DepartmentId == departmentAdmin.DepartmentId);

            ViewBag.AdvisorCount = await _context.Advisors
                .CountAsync(a => a.DepartmentId == departmentAdmin.DepartmentId);

            return View();
        }

        public async Task<IActionResult> ManageStudents()
        {
            var departmentAdmin = await GetCurrentDepartmentAdmin();

            if (departmentAdmin == null)
                return Forbid();

            var students = await _context.Students
                .Include(s => s.ApplicationUser)
                .Include(s => s.Department)
                .Include(s => s.Advisor)
                    .ThenInclude(a => a!.ApplicationUser)
                .Where(s => s.DepartmentId == departmentAdmin.DepartmentId)
                .OrderBy(s => s.ApplicationUser.LastName)
                .ToListAsync();

            return View(students);
        }

        [HttpGet]
        public IActionResult ImportStudents()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ImportStudents(IFormFile excelFile)
        {
            var departmentAdmin = await GetCurrentDepartmentAdmin();

            if (departmentAdmin == null)
                return Forbid();

            if (excelFile == null || excelFile.Length == 0)
            {
                TempData["ErrorMessage"] = "Lütfen bir Excel dosyası seçiniz.";
                return RedirectToAction(nameof(ImportStudents));
            }

            if (!Path.GetExtension(excelFile.FileName)
                .Equals(".xlsx", StringComparison.OrdinalIgnoreCase))
            {
                TempData["ErrorMessage"] = "Yalnızca .xlsx dosyaları yüklenebilir.";
                return RedirectToAction(nameof(ImportStudents));
            }

            if (excelFile.Length > 5 * 1024 * 1024)
            {
                TempData["ErrorMessage"] = "Dosya boyutu en fazla 5 MB olabilir.";
                return RedirectToAction(nameof(ImportStudents));
            }

            var advisors = await _context.Advisors
                .Include(a => a.ApplicationUser)
                .Where(a => a.DepartmentId == departmentAdmin.DepartmentId)
                .ToDictionaryAsync(
                    a => a.ApplicationUser.Email!.ToLower(),
                    a => a.Id);

            int successCount = 0;
            var errors = new List<string>();

            using var stream = excelFile.OpenReadStream();
            using var workbook = new XLWorkbook(stream);

            var worksheet = workbook.Worksheet(1);

            if (worksheet.Cell(1, 1).GetString().Trim() != "FirstName" ||
                worksheet.Cell(1, 2).GetString().Trim() != "LastName" ||
                worksheet.Cell(1, 3).GetString().Trim() != "Email" ||
                worksheet.Cell(1, 4).GetString().Trim() != "Password" ||
                worksheet.Cell(1, 5).GetString().Trim() != "StudentNumber" ||
                worksheet.Cell(1, 6).GetString().Trim() != "AdvisorEmail")
            {
                TempData["ErrorMessage"] =
                    "Excel sütun başlıkları beklenen formatta değil.";
                return RedirectToAction(nameof(ImportStudents));
            }

            var lastUsedRow = worksheet.LastRowUsed();
            int lastRow = lastUsedRow == null ? 1 : lastUsedRow.RowNumber();

            for (int row = 2; row <= lastRow; row++)
            {
                var firstName = worksheet.Cell(row, 1).GetString().Trim();
                var lastName = worksheet.Cell(row, 2).GetString().Trim();
                var email = worksheet.Cell(row, 3).GetString().Trim();
                var password = worksheet.Cell(row, 4).GetString();
                var studentNumber = worksheet.Cell(row, 5).GetString().Trim();
                var advisorEmail = worksheet.Cell(row, 6).GetString()
                    .Trim().ToLower();

                if (string.IsNullOrWhiteSpace(firstName) ||
                    string.IsNullOrWhiteSpace(lastName) ||
                    string.IsNullOrWhiteSpace(email) ||
                    string.IsNullOrWhiteSpace(password) ||
                    string.IsNullOrWhiteSpace(advisorEmail))
                {
                    errors.Add($"{row}. satır: Zorunlu alanlardan biri boş.");
                    continue;
                }

                if (!advisors.TryGetValue(advisorEmail, out int advisorId))
                {
                    errors.Add($"{row}. satır: Danışman bulunamadı veya bu bölüme ait değil.");
                    continue;
                }

                if (await _userManager.FindByEmailAsync(email) != null)
                {
                    errors.Add($"{row}. satır: {email} zaten kayıtlı.");
                    continue;
                }

                var user = new ApplicationUser
                {
                    UserName = email,
                    Email = email,
                    FirstName = firstName,
                    LastName = lastName,
                    StudentNumber = studentNumber
                };

                var result = await _userManager.CreateAsync(user, password);

                if (!result.Succeeded)
                {
                    errors.Add($"{row}. satır: " +
                        string.Join(", ", result.Errors.Select(e => e.Description)));
                    continue;
                }

                var roleResult = await _userManager.AddToRoleAsync(user, "Student");

                if (!roleResult.Succeeded)
                {
                    await _userManager.DeleteAsync(user);
                    errors.Add($"{row}. satır: Öğrenci rolü atanamadı.");
                    continue;
                }

                _context.Students.Add(new Student
                {
                    ApplicationUserId = user.Id,
                    DepartmentId = departmentAdmin.DepartmentId,
                    AdvisorId = advisorId
                });

                try
                {
                    await _context.SaveChangesAsync();
                    successCount++;
                }
                catch
                {
                    await _userManager.DeleteAsync(user);
                    errors.Add($"{row}. satır: Öğrenci kaydedilemedi.");
                }
            }

            TempData["SuccessMessage"] =
                $"{successCount} öğrenci başarıyla eklendi.";

            TempData["ImportErrors"] = string.Join("|", errors);

            return RedirectToAction(nameof(ImportStudents));
        }
        public async Task<IActionResult> ManageAdvisors()
        {
            var departmentAdmin = await GetCurrentDepartmentAdmin();

            if (departmentAdmin == null)
                return Forbid();

            var advisors = await _context.Advisors
                .Include(a => a.ApplicationUser)
                .Include(a => a.DepartmentInfo)
                .Where(a => a.DepartmentId == departmentAdmin.DepartmentId)
                .OrderBy(a => a.ApplicationUser.LastName)
                .ToListAsync();

            return View(advisors);
        }

        private async Task LoadDepartmentAdvisors(int departmentId)
        {
            ViewBag.Advisors = await _context.Advisors
                .Include(a => a.ApplicationUser)
                .Where(a => a.DepartmentId == departmentId)
                .OrderBy(a => a.ApplicationUser.LastName)
                .ToListAsync();
        }

        [HttpGet]
        public async Task<IActionResult> CreateStudent()
        {
            var departmentAdmin = await GetCurrentDepartmentAdmin();

            if (departmentAdmin == null)
                return Forbid();

            await LoadDepartmentAdvisors(departmentAdmin.DepartmentId);

            return View(new CreateDepartmentStudentViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateStudent(
            CreateDepartmentStudentViewModel model)
        {
            var departmentAdmin = await GetCurrentDepartmentAdmin();

            if (departmentAdmin == null)
                return Forbid();

            var advisor = await _context.Advisors
                .FirstOrDefaultAsync(a =>
                    a.Id == model.AdvisorId &&
                    a.DepartmentId == departmentAdmin.DepartmentId);

            if (advisor == null)
            {
                ModelState.AddModelError(
                    nameof(model.AdvisorId),
                    "Geçerli bir danışman seçiniz.");
            }

            if (!ModelState.IsValid)
            {
                await LoadDepartmentAdvisors(departmentAdmin.DepartmentId);
                return View(model);
            }

            var user = new ApplicationUser
            {
                UserName = model.Email,
                Email = model.Email,
                FirstName = model.FirstName,
                LastName = model.LastName,
                StudentNumber = model.StudentNumber
            };

            var result = await _userManager.CreateAsync(user, model.Password);

            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                    ModelState.AddModelError(string.Empty, error.Description);

                await LoadDepartmentAdvisors(departmentAdmin.DepartmentId);
                return View(model);
            }

            var roleResult = await _userManager.AddToRoleAsync(user, "Student");

            if (!roleResult.Succeeded)
            {
                await _userManager.DeleteAsync(user);

                foreach (var error in roleResult.Errors)
                    ModelState.AddModelError(string.Empty, error.Description);

                await LoadDepartmentAdvisors(departmentAdmin.DepartmentId);
                return View(model);
            }

            var student = new Student
            {
                ApplicationUserId = user.Id,
                DepartmentId = departmentAdmin.DepartmentId,
                AdvisorId = advisor!.Id
            };

            _context.Students.Add(student);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch
            {
                await _userManager.DeleteAsync(user);

                ModelState.AddModelError(
                    string.Empty,
                    "Öğrenci kaydedilemedi. Lütfen tekrar deneyiniz.");

                await LoadDepartmentAdvisors(departmentAdmin.DepartmentId);
                return View(model);
            }

            TempData["SuccessMessage"] = "Öğrenci başarıyla oluşturuldu.";

            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public IActionResult CreateAdvisor()
        {
            return View(new CreateDepartmentAdvisorViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateAdvisor(
            CreateDepartmentAdvisorViewModel model)
        {
            var departmentAdmin = await GetCurrentDepartmentAdmin();

            if (departmentAdmin == null)
                return Forbid();

            if (!ModelState.IsValid)
                return View(model);

            var user = new ApplicationUser
            {
                UserName = model.Email,
                Email = model.Email,
                FirstName = model.FirstName,
                LastName = model.LastName
            };

            var result = await _userManager.CreateAsync(user, model.Password);

            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                    ModelState.AddModelError(string.Empty, error.Description);

                return View(model);
            }

            var roleResult = await _userManager.AddToRoleAsync(user, "Advisor");

            if (!roleResult.Succeeded)
            {
                await _userManager.DeleteAsync(user);

                foreach (var error in roleResult.Errors)
                    ModelState.AddModelError(string.Empty, error.Description);

                return View(model);
            }

            var advisor = new Advisor
            {
                ApplicationUserId = user.Id,
                DepartmentId = departmentAdmin.DepartmentId,
                OfficeLocation = model.OfficeLocation
            };

            _context.Advisors.Add(advisor);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch
            {
                await _userManager.DeleteAsync(user);
                ModelState.AddModelError(
                    string.Empty,
                    "Danışman kaydedilemedi. Lütfen tekrar deneyiniz.");

                return View(model);
            }

            TempData["SuccessMessage"] = "Danışman başarıyla oluşturuldu.";

            return RedirectToAction(nameof(Index));
        }
    }
}
