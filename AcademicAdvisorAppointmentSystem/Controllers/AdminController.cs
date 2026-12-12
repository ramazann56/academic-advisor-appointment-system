using Microsoft.EntityFrameworkCore;
using AcademicAdvisorAppointmentSystem.Data;
using AcademicAdvisorAppointmentSystem.Models;
using AcademicAdvisorAppointmentSystem.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;


namespace AcademicAdvisorAppointmentSystem.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ApplicationDbContext _context;
        private readonly SignInManager<ApplicationUser> _signInManager;

        public async Task<IActionResult> ManageAcademicStructureRequests()
        {
            var requests = await _context.AcademicStructureRequests
                .Where(r => r.Status == "Onay Bekliyor")
                .OrderByDescending(r => r.RequestDate)
                .ToListAsync();

            return View(requests);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApproveAcademicStructureRequest(int id)
        {
            var request = await _context.AcademicStructureRequests
                .FirstOrDefaultAsync(r => r.Id == id);

            if (request == null || request.Status != "Onay Bekliyor")
                return NotFound();

            var facultyName = request.FacultyName.Trim();
            var departmentName = request.DepartmentName.Trim();

            var faculty = await _context.Faculties
                .FirstOrDefaultAsync(f => f.Name == facultyName);

            if (faculty == null)
            {
                faculty = new Faculty { Name = facultyName };
                _context.Faculties.Add(faculty);
                await _context.SaveChangesAsync();
            }

            var departmentExists = await _context.Departments
                .AnyAsync(d => d.FacultyId == faculty.Id &&
                               d.Name == departmentName);

            if (!departmentExists)
            {
                _context.Departments.Add(new Department
                {
                    Name = departmentName,
                    FacultyId = faculty.Id
                });
            }

            request.Status = "Onaylandı";

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Başvuru onaylandı. Fakülte ve bölüm akademik yapıya eklendi.";

            return RedirectToAction(nameof(ManageAcademicStructureRequests));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RejectAcademicStructureRequest(int id)
        {
            var request = await _context.AcademicStructureRequests
                .FirstOrDefaultAsync(r => r.Id == id);

            if (request == null || request.Status != "Onay Bekliyor")
                return NotFound();

            request.Status = "Reddedildi";

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Başvuru reddedildi.";

            return RedirectToAction(nameof(ManageAcademicStructureRequests));
        }
        public AdminController(
      UserManager<ApplicationUser> userManager,
      ApplicationDbContext context,
      SignInManager<ApplicationUser> signInManager)
        {
            _userManager = userManager;
            _context = context;
            _signInManager = signInManager;
        }

        public IActionResult Index()
        {
            return View();
        }

        [HttpGet]
        public async Task<IActionResult> CreateAdvisor()
        {
            ViewBag.Departments = await _context.Departments
                .Include(d => d.Faculty)
                .OrderBy(d => d.Faculty.Name)
                .ThenBy(d => d.Name)
                .ToListAsync();

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateAdvisor(CreateAdvisorViewModel model)
        {
            if (model.DepartmentId.HasValue)
            {
                bool departmentExists = await _context.Departments
                    .AnyAsync(d => d.Id == model.DepartmentId.Value);

                if (!departmentExists)
                {
                    ModelState.AddModelError(
                        "DepartmentId",
                        "Seçilen bölüm bulunamadı.");
                }
            }

            if (!ModelState.IsValid)
            {
                ViewBag.Departments = await _context.Departments
                    .Include(d => d.Faculty)
                    .OrderBy(d => d.Faculty.Name)
                    .ThenBy(d => d.Name)
                    .ToListAsync();

                return View(model);
            }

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
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }

                ViewBag.Departments = await _context.Departments
                    .Include(d => d.Faculty)
                    .OrderBy(d => d.Faculty.Name)
                    .ThenBy(d => d.Name)
                    .ToListAsync();

                return View(model);
            }

            var roleResult = await _userManager.AddToRoleAsync(user, "Advisor");

            if (!roleResult.Succeeded)
            {
                await _userManager.DeleteAsync(user);

                foreach (var error in roleResult.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }

                ViewBag.Departments = await _context.Departments
                    .Include(d => d.Faculty)
                    .OrderBy(d => d.Faculty.Name)
                    .ThenBy(d => d.Name)
                    .ToListAsync();

                return View(model);
            }

            var advisor = new Advisor
            {
                ApplicationUserId = user.Id,
                DepartmentId = model.DepartmentId,
                OfficeLocation = model.OfficeLocation
            };

            _context.Advisors.Add(advisor);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Danışman başarıyla oluşturuldu.";

            return RedirectToAction("Index");
        }


        // Fakülte ve bölüm yönetim ekranı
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

        // Yeni fakülte ekleme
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

            _context.Faculties.Add(new Faculty
            {
                Name = name
            });

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Fakülte başarıyla eklendi.";

            return RedirectToAction(nameof(ManageAcademicStructure));
        }

        // Yeni bölüm ekleme
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateDepartment(
            string name, int facultyId)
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
                .AnyAsync(d => d.FacultyId == facultyId
                            && d.Name == name);

            if (departmentExists)
            {
                TempData["ErrorMessage"] =
                    "Bu bölüm seçilen fakültede zaten kayıtlı.";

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


        public async Task<IActionResult> ManageAppointments()
        {
            var appointments = await _context.Appointments
                .Include(a => a.Student)
                    .ThenInclude(s => s.ApplicationUser)
                .Include(a => a.Advisor)
                    .ThenInclude(a => a.ApplicationUser)
                .Include(a => a.Availability)
                .OrderByDescending(a => a.AppointmentDate)
                .ToListAsync();

            return View(appointments);
        }


        public async Task<IActionResult> ManageStudents()
        {
            var studentUsers = await _userManager.GetUsersInRoleAsync("Student");
            var advisorUsers = await _userManager.GetUsersInRoleAsync("Advisor");
            var adminUsers = await _userManager.GetUsersInRoleAsync("Admin");

            var excludedIds = advisorUsers
                .Select(u => u.Id)
                .Concat(adminUsers.Select(u => u.Id))
                .ToList();
            var wrongAhmet = await _userManager.FindByEmailAsync(
    "ahmet.yilmaz2026@gmail.com");

            if (wrongAhmet != null)
            {
                excludedIds.Add(wrongAhmet.Id);
            }

            var studentUserIds = studentUsers
                .Where(u => !excludedIds.Contains(u.Id))
                .Select(u => u.Id)
                .ToList();

            var students = await _context.Students
                .Include(s => s.ApplicationUser)
                .Include(s => s.Department)
                .Where(s => studentUserIds.Contains(s.ApplicationUserId))
                .OrderBy(s => s.ApplicationUser.LastName)
                .ToListAsync();

            return View(students);
        }

        public async Task<IActionResult> ManageAdvisors()
        {
            var advisors = await _context.Advisors
                .Include(a => a.ApplicationUser)
                .Include(a => a.DepartmentInfo)
                .OrderBy(a => a.ApplicationUser.LastName)
                .ToListAsync();

            return View(advisors);
        }


        
        [HttpGet]
        public async Task<IActionResult> ManageProfile()
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return NotFound();

            var model = new AdminProfileViewModel
            {
                FirstName = user.FirstName,
                LastName = user.LastName,
                Email = user.Email ?? ""
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]



      
        public async Task<IActionResult> ManageProfile(AdminProfileViewModel model)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return NotFound();

            bool changingPassword =
                !string.IsNullOrWhiteSpace(model.NewPassword);

            // Yeni şifre alanlarını kontrol et
            if (changingPassword)
            {
                if (string.IsNullOrWhiteSpace(model.CurrentPassword))
                {
                    ModelState.AddModelError("CurrentPassword",
                        "Mevcut şifrenizi girmelisiniz.");
                }

                if (string.IsNullOrWhiteSpace(model.ConfirmNewPassword))
                {
                    ModelState.AddModelError("ConfirmNewPassword",
                        "Yeni şifre tekrarını girmelisiniz.");
                }

                if (model.NewPassword != model.ConfirmNewPassword)
                {
                    ModelState.AddModelError("ConfirmNewPassword",
                        "Yeni şifreler eşleşmiyor.");
                }
            }
            else if (!string.IsNullOrWhiteSpace(model.ConfirmNewPassword))
            {
                ModelState.AddModelError("NewPassword",
                    "Yeni şifrenizi de girmelisiniz.");
            }

            if (!ModelState.IsValid)
                return View(model);

            // Mevcut şifrenin doğruluğunu kontrol et
            if (changingPassword)
            {
                var passwordCorrect = await _userManager.CheckPasswordAsync(
                    user, model.CurrentPassword!);

                if (!passwordCorrect)
                {
                    ModelState.AddModelError("CurrentPassword",
                        "Mevcut şifreniz hatalı.");
                    return View(model);
                }
            }

            // Yeni e-posta adresinin başka hesapta olup olmadığını kontrol et
            var newEmail = model.Email.Trim();

            if (!string.Equals(user.Email, newEmail,
                StringComparison.OrdinalIgnoreCase))
            {
                var existingUser = await _userManager.FindByEmailAsync(newEmail);

                if (existingUser != null && existingUser.Id != user.Id)
                {
                    ModelState.AddModelError("Email",
                        "Bu e-posta başka bir hesap tarafından kullanılıyor.");
                    return View(model);
                }
            }

            // Ad ve soyadı güncelle
            user.FirstName = model.FirstName.Trim();
            user.LastName = model.LastName.Trim();

            var updateResult = await _userManager.UpdateAsync(user);

            if (!updateResult.Succeeded)
            {
                foreach (var error in updateResult.Errors)
                    ModelState.AddModelError("", error.Description);

                return View(model);
            }

            // E-posta ve kullanıcı adını güncelle
            if (!string.Equals(user.Email, newEmail,
                StringComparison.OrdinalIgnoreCase))
            {
                var emailResult = await _userManager.SetEmailAsync(user, newEmail);

                if (!emailResult.Succeeded)
                {
                    foreach (var error in emailResult.Errors)
                        ModelState.AddModelError("", error.Description);

                    return View(model);
                }

                var usernameResult = await _userManager.SetUserNameAsync(user, newEmail);

                if (!usernameResult.Succeeded)
                {
                    foreach (var error in usernameResult.Errors)
                        ModelState.AddModelError("", error.Description);

                    return View(model);
                }
            }

            // Şifreyi en son değiştir
            if (changingPassword)
            {
                var passwordResult = await _userManager.ChangePasswordAsync(
                    user,
                    model.CurrentPassword!,
                    model.NewPassword!);

                if (!passwordResult.Succeeded)
                {
                    foreach (var error in passwordResult.Errors)
                        ModelState.AddModelError("NewPassword", error.Description);

                    return View(model);
                }
            }

            await _signInManager.RefreshSignInAsync(user);

            TempData["SuccessMessage"] = "Hesap bilgileriniz güncellendi.";

            return RedirectToAction(nameof(ManageProfile));
        }




    }
}
