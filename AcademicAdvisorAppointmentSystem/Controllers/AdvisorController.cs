
using AcademicAdvisorAppointmentSystem.Data;
using AcademicAdvisorAppointmentSystem.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AcademicAdvisorAppointmentSystem.Controllers
{
    [Authorize(Roles = "Advisor")]
    public class AdvisorController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public AdvisorController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            var userId = _userManager.GetUserId(User);

            var advisor = await _context.Advisors
                .Include(a => a.DepartmentInfo)
                .FirstOrDefaultAsync(a => a.ApplicationUserId == userId);

            if (advisor == null)
            {
                return NotFound("Danışman kaydı bulunamadı.");
            }

            var user = await _userManager.GetUserAsync(User);

            ViewBag.FirstName = user?.FirstName;
            ViewBag.LastName = user?.LastName;

            // Dinamik bölüm bilgisi
            ViewBag.Department = advisor.DepartmentInfo?.Name;

            ViewBag.OfficeLocation = advisor.OfficeLocation;


            return View();
        }

        // Danışmanın uygunluk saatlerini görüntüle
        // Danışmana atanmış öğrencileri görüntüle
        public async Task<IActionResult> MyStudents()
        {
            var userId = _userManager.GetUserId(User);

            var advisor = await _context.Advisors
                .FirstOrDefaultAsync(a => a.ApplicationUserId == userId);

            if (advisor == null)
                return NotFound("Danışman kaydı bulunamadı.");

            var students = await _context.Students
                .Include(s => s.ApplicationUser)
                .Include(s => s.Department)
                .Where(s => s.AdvisorId == advisor.Id)
                .OrderBy(s => s.ApplicationUser.LastName)
                .ToListAsync();

            return View(students);
        }
        public async Task<IActionResult> Availability()
        {
            var userId = _userManager.GetUserId(User);

            var advisor = await _context.Advisors
                .FirstOrDefaultAsync(a => a.ApplicationUserId == userId);

            if (advisor == null)
            {
                return NotFound("Danışman kaydı bulunamadı.");
            }

            var availabilities = await _context.Availabilities
                .Where(a => a.AdvisorId == advisor.Id)
                .OrderBy(a => a.StartTime)
                .ToListAsync();

            return View(availabilities);
        }

        // Yeni uygunluk saati ekle
        [HttpPost]
        [ValidateAntiForgeryToken]

        public async Task<IActionResult> CreateAvailability(
    DateTime startTime, DateTime endTime)
        {
            var userId = _userManager.GetUserId(User);

            var advisor = await _context.Advisors
                .FirstOrDefaultAsync(a => a.ApplicationUserId == userId);

            if (advisor == null)
            {
                return NotFound("Danışman kaydı bulunamadı.");
            }

            if (startTime <= DateTime.Now || endTime <= startTime)
            {
                TempData["Error"] = "Geçerli bir gelecek tarih ve saat aralığı giriniz.";
                return RedirectToAction(nameof(Availability));
            }

            var hasOverlap = await _context.Availabilities.AnyAsync(a =>
                a.AdvisorId == advisor.Id &&
                a.IsActive &&
                startTime < a.EndTime &&
                endTime > a.StartTime);

            if (hasOverlap)
            {
                TempData["Error"] = "Bu saat aralığı mevcut bir müsaitlikle çakışıyor.";
                return RedirectToAction(nameof(Availability));
            }

            var availability = new Availability
            {
                AdvisorId = advisor.Id,
                StartTime = startTime,
                EndTime = endTime,
                IsActive = true
            };

            _context.Availabilities.Add(availability);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Uygunluk saati başarıyla eklendi.";

            return RedirectToAction(nameof(Availability));
        }


        // Uygunluk saatini pasifleştir
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeactivateAvailability(int id)
        {
            var userId = _userManager.GetUserId(User);

            var advisor = await _context.Advisors
                .FirstOrDefaultAsync(a => a.ApplicationUserId == userId);

            if (advisor == null)
            {
                return NotFound("Danışman kaydı bulunamadı.");
            }

            var availability = await _context.Availabilities
                .FirstOrDefaultAsync(a => a.Id == id && a.AdvisorId == advisor.Id);

            if (availability == null)
            {
                return NotFound("Uygunluk saati bulunamadı.");
            }

            availability.IsActive = false;
            await _context.SaveChangesAsync();

            TempData["Success"] = "Uygunluk saati pasifleştirildi.";

            return RedirectToAction(nameof(Availability));
        }


        // Pasif uygunluk saatini tekrar aktifleştir
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ActivateAvailability(int id)
        {
            var userId = _userManager.GetUserId(User);

            var advisor = await _context.Advisors
                .FirstOrDefaultAsync(a => a.ApplicationUserId == userId);

            if (advisor == null)
            {
                return NotFound("Danışman kaydı bulunamadı.");
            }

            var availability = await _context.Availabilities
                .FirstOrDefaultAsync(a => a.Id == id && a.AdvisorId == advisor.Id);

            if (availability == null)
            {
                return NotFound("Uygunluk saati bulunamadı.");
            }

            if (availability.EndTime <= DateTime.Now)
            {
                TempData["Error"] = "Geçmiş bir saat aktifleştirilemez.";
                return RedirectToAction(nameof(Availability));
            }

            availability.IsActive = true;
            await _context.SaveChangesAsync();

            TempData["Success"] = "Uygunluk saati tekrar aktifleştirildi.";

            return RedirectToAction(nameof(Availability));
        }



        // Danışmana gelen randevu taleplerini görüntüle
        public async Task<IActionResult> AppointmentRequests()
        {
            var userId = _userManager.GetUserId(User);

            var advisor = await _context.Advisors
                .FirstOrDefaultAsync(a => a.ApplicationUserId == userId);

            if (advisor == null)
            {
                return NotFound("Danışman kaydı bulunamadı.");
            }

            var appointments = await _context.Appointments
                .Include(a => a.Student)
                    .ThenInclude(s => s.ApplicationUser)
                .Include(a => a.Availability)
                .Where(a =>
                    a.AdvisorId == advisor.Id &&
                    a.Status == AppointmentStatus.Pending)
                .OrderBy(a => a.AppointmentDate)
                .ToListAsync();

            return View(appointments);
        }


        // Randevu talebini onayla
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApproveAppointment(int id)
        {
            var userId = _userManager.GetUserId(User);

            var advisor = await _context.Advisors
                .FirstOrDefaultAsync(a => a.ApplicationUserId == userId);

            if (advisor == null)
                return NotFound("Danışman kaydı bulunamadı.");

            var appointment = await _context.Appointments
                .FirstOrDefaultAsync(a =>
                    a.Id == id &&
                    a.AdvisorId == advisor.Id &&
                    a.Status == AppointmentStatus.Pending);

            if (appointment == null)
                return NotFound("Bekleyen randevu talebi bulunamadı.");

            appointment.Status = AppointmentStatus.Approved;
            appointment.ConfirmationEmailPending = true;
            await _context.SaveChangesAsync();

            TempData["Success"] = "Randevu talebi onaylandı.";

            return RedirectToAction(nameof(AppointmentRequests));
        }

        // Randevu talebini reddet
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RejectAppointment(int id)
        {
            var userId = _userManager.GetUserId(User);

            var advisor = await _context.Advisors
                .FirstOrDefaultAsync(a => a.ApplicationUserId == userId);

            if (advisor == null)
                return NotFound("Danışman kaydı bulunamadı.");

            var appointment = await _context.Appointments
                .FirstOrDefaultAsync(a =>
                    a.Id == id &&
                    a.AdvisorId == advisor.Id &&
                    a.Status == AppointmentStatus.Pending);

            if (appointment == null)
                return NotFound("Bekleyen randevu talebi bulunamadı.");

            appointment.Status = AppointmentStatus.Rejected;

            await _context.SaveChangesAsync();

            TempData["Success"] = "Randevu talebi reddedildi.";

            return RedirectToAction(nameof(AppointmentRequests));
        }
    
    
        // Danışmanın tüm randevularını görüntüle
        public async Task<IActionResult> MyAppointments()
        {
            var userId = _userManager.GetUserId(User);

            var advisor = await _context.Advisors
                .FirstOrDefaultAsync(a => a.ApplicationUserId == userId);

            if (advisor == null)
            {
                return NotFound("Danışman kaydı bulunamadı.");
            }

            var appointments = await _context.Appointments
                .Include(a => a.Student)
                    .ThenInclude(s => s.ApplicationUser)
                .Include(a => a.Availability)
                .Where(a => a.AdvisorId == advisor.Id)
                .OrderByDescending(a => a.AppointmentDate)
                .ToListAsync();

            return View(appointments);
        }
        // Danışmanın duyurularını görüntüle
        public async Task<IActionResult> Announcements()
        {
            var userId = _userManager.GetUserId(User);

            var advisor = await _context.Advisors
                .FirstOrDefaultAsync(a => a.ApplicationUserId == userId);

            if (advisor == null)
                return NotFound("Danışman kaydı bulunamadı.");

            var announcements = await _context.Announcements
                .Where(a => a.AdvisorId == advisor.Id)
                .OrderByDescending(a => a.CreatedAt)
                .ToListAsync();

            return View(announcements);
        }

        // Yeni duyuru paylaş
        [HttpPost]
        [ValidateAntiForgeryToken]
       
        public async Task<IActionResult> CreateAnnouncement(
    string title, string content, int audience)
        {
            var userId = _userManager.GetUserId(User);

            var advisor = await _context.Advisors
                .FirstOrDefaultAsync(a => a.ApplicationUserId == userId);

            if (advisor == null)
                return NotFound("Danışman kaydı bulunamadı.");

            if (string.IsNullOrWhiteSpace(title) ||
                string.IsNullOrWhiteSpace(content))
            {
                TempData["Error"] = "Başlık ve duyuru içeriği boş bırakılamaz.";
                return RedirectToAction(nameof(Announcements));
            }

            if (title.Length > 150 || (audience != 0 && audience != 1))
            {
                TempData["Error"] = "Geçersiz duyuru bilgisi.";
                return RedirectToAction(nameof(Announcements));
            }

            var announcement = new Announcement
            {
                Title = title.Trim(),
                Content = content.Trim(),
                AdvisorId = advisor.Id,
                CreatedAt = DateTime.Now,
                Audience = audience
            };

            _context.Announcements.Add(announcement);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Duyuru başarıyla paylaşıldı.";

            return RedirectToAction(nameof(Announcements));
        }

        // Danışmanın kendi duyurusunu silmesi
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteAnnouncement(int id)
        {
            var userId = _userManager.GetUserId(User);

            var advisor = await _context.Advisors
                .FirstOrDefaultAsync(a => a.ApplicationUserId == userId);

            if (advisor == null)
                return NotFound("Danışman kaydı bulunamadı.");

            var announcement = await _context.Announcements
                .FirstOrDefaultAsync(a =>
                    a.Id == id && a.AdvisorId == advisor.Id);

            if (announcement == null)
                return NotFound("Duyuru bulunamadı.");

            _context.Announcements.Remove(announcement);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Duyuru silindi.";

            return RedirectToAction(nameof(Announcements));
        }
    }
    }
