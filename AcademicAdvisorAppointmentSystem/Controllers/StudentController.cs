
using AcademicAdvisorAppointmentSystem.Data;
using AcademicAdvisorAppointmentSystem.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;

namespace AcademicAdvisorAppointmentSystem.Controllers
{
    [Authorize(Roles = "Student")]
    public class StudentController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public StudentController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // Danışmanları ve aktif uygunluk saatlerini listele
        public async Task<IActionResult> Advisors()
        {
            var userId = _userManager.GetUserId(User);

            var student = await _context.Students
                .FirstOrDefaultAsync(s => s.ApplicationUserId == userId);

            if (student == null)
            {
                return NotFound("Öğrenci kaydı bulunamadı.");
            }

            if (student.DepartmentId == null)
            {
                return View(new List<Advisor>());
            }

            var advisors = await _context.Advisors
                .Include(a => a.ApplicationUser)
                .Include(a => a.DepartmentInfo)
                .Where(a => a.DepartmentId == student.DepartmentId)
                .ToListAsync();

            return View(advisors);
        }


        // Seçilen danışmanın uygunluk saatlerini göster
        public async Task<IActionResult> Availability(int advisorId)
        {
            var userId = _userManager.GetUserId(User);

            var student = await _context.Students
                .FirstOrDefaultAsync(s => s.ApplicationUserId == userId);

            if (student == null)
            {
                return NotFound("Öğrenci kaydı bulunamadı.");
            }

            var advisor = await _context.Advisors
                .Include(a => a.ApplicationUser)
                .FirstOrDefaultAsync(a =>
                    a.Id == advisorId &&
                    student.DepartmentId != null &&
                    a.DepartmentId == student.DepartmentId);

            if (advisor == null)
            {
                return NotFound("Bu danışmana erişim yetkiniz bulunmuyor.");
            }

            ViewBag.AdvisorName =
                advisor.ApplicationUser.FirstName + " " +
                advisor.ApplicationUser.LastName;

            var availabilities = await _context.Availabilities
                .Where(a =>
                    a.AdvisorId == advisorId &&
                    a.IsActive &&
                    a.EndTime > DateTime.Now &&
                    !_context.Appointments.Any(r =>
                        r.AvailabilityId == a.Id &&
                        (r.Status == AppointmentStatus.Pending ||
                         r.Status == AppointmentStatus.Approved)))
                .OrderBy(a => a.StartTime)
                .ToListAsync();

            return View(availabilities);
        }




        // Öğrenci randevu talebi oluşturur
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> BookAppointment(
            int availabilityId, string? description)
        {
            var userId = _userManager.GetUserId(User);

            var student = await _context.Students
                .FirstOrDefaultAsync(s => s.ApplicationUserId == userId);

            if (student == null)
            {
                return NotFound("Öğrenci kaydı bulunamadı.");
            }

            var availability = await _context.Availabilities
    .FirstOrDefaultAsync(a =>
        a.Id == availabilityId &&
        a.IsActive &&
        a.EndTime > DateTime.Now &&
        student.DepartmentId != null &&
        _context.Advisors.Any(ad =>
            ad.Id == a.AdvisorId &&
            ad.DepartmentId == student.DepartmentId));

            if (availability == null)
            {
                TempData["Error"] = "Bu uygunluk saati artık kullanılamıyor.";
                return RedirectToAction(nameof(Advisors));
            }

            var existingAppointment = await _context.Appointments
                .AnyAsync(a =>
                    a.AvailabilityId == availabilityId &&
                    (a.Status == AppointmentStatus.Pending ||
                     a.Status == AppointmentStatus.Approved));

            if (existingAppointment)
            {
                TempData["Error"] = "Bu saat için zaten bir randevu talebi bulunuyor.";
                return RedirectToAction(nameof(Availability),
                    new { advisorId = availability.AdvisorId });
            }

            var appointment = new Appointment
            {
                StudentId = student.Id,
                AdvisorId = availability.AdvisorId,
                AvailabilityId = availability.Id,
                AppointmentDate = availability.StartTime,
                Description = description,
                Status = AppointmentStatus.Pending
            };

            _context.Appointments.Add(appointment);
            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException ex) when (
                ex.InnerException is SqlException sqlException &&
                (sqlException.Number == 2601 || sqlException.Number == 2627))
            {
                TempData["Error"] = "Bu saat için zaten bir randevu talebi bulunuyor.";

                return RedirectToAction(nameof(Availability),
                    new { advisorId = availability.AdvisorId });
            }

            TempData["Success"] = "Randevu talebiniz başarıyla oluşturuldu.";

            return RedirectToAction(nameof(Availability),
                new { advisorId = availability.AdvisorId });
        }


        // Öğrencinin kendi randevularını görüntüle
        public async Task<IActionResult> MyAppointments()
        {
            var userId = _userManager.GetUserId(User);

            var student = await _context.Students
                .FirstOrDefaultAsync(s => s.ApplicationUserId == userId);

            if (student == null)
            {
                return NotFound("Öğrenci kaydı bulunamadı.");
            }

            var appointments = await _context.Appointments
                .Include(a => a.Advisor)
                    .ThenInclude(a => a.ApplicationUser)
                .Include(a => a.Availability)
                .Where(a => a.StudentId == student.Id)
                .OrderByDescending(a => a.AppointmentDate)
                .ToListAsync();

            return View(appointments);
        }


        // Öğrenci kendi randevusunu iptal eder
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CancelAppointment(int id)
        {
            var userId = _userManager.GetUserId(User);

            var student = await _context.Students
                .FirstOrDefaultAsync(s => s.ApplicationUserId == userId);

            if (student == null)
            {
                return NotFound("Öğrenci kaydı bulunamadı.");
            }

            var appointment = await _context.Appointments
                .FirstOrDefaultAsync(a =>
                    a.Id == id &&
                    a.StudentId == student.Id &&
                    (a.Status == AppointmentStatus.Pending ||
                     a.Status == AppointmentStatus.Approved));

            if (appointment == null)
            {
                TempData["Error"] = "İptal edilebilir randevu bulunamadı.";
                return RedirectToAction(nameof(MyAppointments));
            }

            if (appointment.AppointmentDate <= DateTime.Now)
            {
                TempData["Error"] = "Geçmiş tarihli randevular iptal edilemez.";
                return RedirectToAction(nameof(MyAppointments));
            }

            appointment.Status = AppointmentStatus.Cancelled;

            await _context.SaveChangesAsync();

            TempData["Success"] = "Randevunuz başarıyla iptal edildi.";

            return RedirectToAction(nameof(MyAppointments));
        }
    
    // Öğrencinin görebileceği duyuruları listele
public async Task<IActionResult> Announcements()
        {
            var userId = _userManager.GetUserId(User);

            var student = await _context.Students
                .FirstOrDefaultAsync(s => s.ApplicationUserId == userId);

            if (student == null)
                return NotFound("Öğrenci kaydı bulunamadı.");

            var announcements = await _context.Announcements
                .Include(a => a.Advisor)
                    .ThenInclude(a => a!.ApplicationUser)
                .Where(a =>
                    (a.Audience == 0 &&
                     student.DepartmentId != null &&
                     a.Advisor!.DepartmentId == student.DepartmentId)
                    ||
                    (a.Audience == 1 &&
                     _context.Appointments.Any(r =>
                         r.StudentId == student.Id &&
                         r.AdvisorId == a.AdvisorId &&
                         r.Status == AppointmentStatus.Approved)))
                .OrderByDescending(a => a.CreatedAt)
                .ToListAsync();

            return View(announcements);
        }
    }
    }
