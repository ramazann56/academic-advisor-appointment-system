
using AcademicAdvisorAppointmentSystem.Data;
using AcademicAdvisorAppointmentSystem.Models;
using Microsoft.EntityFrameworkCore;

namespace AcademicAdvisorAppointmentSystem.Services
{
    public class AppointmentEmailBackgroundService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<AppointmentEmailBackgroundService> _logger;

        public AppointmentEmailBackgroundService(
            IServiceScopeFactory scopeFactory,
            ILogger<AppointmentEmailBackgroundService> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(
            CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await CheckAppointmentsAsync(stoppingToken);
                    await SendDailyScheduleEmailsAsync(stoppingToken);
                }
                catch (OperationCanceledException)
                    when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(
                        ex,
                        "An error occurred while checking appointment emails.");
                }

                await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
            }
        }

        private async Task CheckAppointmentsAsync(
            CancellationToken cancellationToken)
        {
            using var scope = _scopeFactory.CreateScope();

            var context = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            var emailSender = scope.ServiceProvider
                .GetRequiredService<IEmailSender>();

            var now = DateTime.Now;

            var appointments = await context.Appointments
                .Include(a => a.Student)
                .ThenInclude(s => s.ApplicationUser)
                .Where(a =>
                    a.Status == AppointmentStatus.Approved &&
                    (
                        (a.ConfirmationEmailPending &&
                         !a.ConfirmationEmailSent)
                        ||
                        (!a.ReminderEmailSent &&
                         a.AppointmentDate > now &&
                         a.AppointmentDate <= now.AddHours(24))
                    ))
                .ToListAsync(cancellationToken);

            foreach (var appointment in appointments)
            {
                var studentEmail = appointment.Student?
                    .ApplicationUser?.Email;

                if (string.IsNullOrWhiteSpace(studentEmail))
                {
                    _logger.LogWarning(
                        "No email address found for appointment {Id}.",
                        appointment.Id);

                    continue;
                }

                try
                {
                    if (appointment.ConfirmationEmailPending &&
                        !appointment.ConfirmationEmailSent)
                    {
                        var subject = "Your appointment has been approved";

                        var body = $"""
                            <h2>Appointment Approved</h2>
                            <p>Your academic advisor appointment has been approved.</p>
                            <p><strong>Date:</strong>
                            {appointment.AppointmentDate:dd MMMM yyyy HH:mm}</p>
                            <p>Thank you.</p>
                            """;

                        await emailSender.SendEmailAsync(
                            studentEmail,
                            subject,
                            body,
                            cancellationToken);

                        appointment.ConfirmationEmailPending = false;
                        appointment.ConfirmationEmailSent = true;
                        appointment.ConfirmationEmailSentAt = DateTime.Now;

                        await context.SaveChangesAsync(cancellationToken);

                        _logger.LogInformation(
                            "Confirmation email sent for appointment {Id}.",
                            appointment.Id);
                    }

                    if (!appointment.ReminderEmailSent &&
                        appointment.AppointmentDate > DateTime.Now &&
                        appointment.AppointmentDate <= DateTime.Now.AddHours(24))
                    {
                        var subject = "Appointment Reminder";

                        var body = $"""
                            <h2>Appointment Reminder</h2>
                            <p>This is a reminder that your academic advisor appointment is coming up within 24 hours.</p>
                            <p><strong>Date:</strong>
                            {appointment.AppointmentDate:dd MMMM yyyy HH:mm}</p>
                            <p>We look forward to seeing you.</p>
                            """;

                        await emailSender.SendEmailAsync(
                            studentEmail,
                            subject,
                            body,
                            cancellationToken);

                        appointment.ReminderEmailSent = true;
                        appointment.ReminderEmailSentAt = DateTime.Now;

                        await context.SaveChangesAsync(cancellationToken);

                        _logger.LogInformation(
                            "Reminder email sent for appointment {Id}.",
                            appointment.Id);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(
                        ex,
                        "Could not send email for appointment {Id}.",
                        appointment.Id);
                }
            }
        }

        private async Task SendDailyScheduleEmailsAsync(
            CancellationToken cancellationToken)
        {
            var now = DateTime.Now;

            if (now.Hour < 18)
                return;

            using var scope = _scopeFactory.CreateScope();

            var context = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            var emailSender = scope.ServiceProvider
                .GetRequiredService<IEmailSender>();

            var tomorrow = DateTime.Today.AddDays(1);
            var dayAfterTomorrow = tomorrow.AddDays(1);

            var advisors = await context.Advisors
                .Include(a => a.ApplicationUser)
                .Where(a =>
                    a.LastDailyScheduleEmailSentDate == null ||
                    a.LastDailyScheduleEmailSentDate.Value.Date < DateTime.Today)
                .ToListAsync(cancellationToken);

            foreach (var advisor in advisors)
            {
                var email = advisor.ApplicationUser?.Email;

                if (string.IsNullOrWhiteSpace(email))
                    continue;

                try
                {
                    var appointments = await context.Appointments
                        .Include(a => a.Student)
                            .ThenInclude(s => s.ApplicationUser)
                        .Where(a =>
                            a.AdvisorId == advisor.Id &&
                            (a.Status == AppointmentStatus.Pending ||
                             a.Status == AppointmentStatus.Approved) &&
                            a.AppointmentDate >= tomorrow &&
                            a.AppointmentDate < dayAfterTomorrow)
                        .OrderBy(a => a.AppointmentDate)
                        .ToListAsync(cancellationToken);

                    var rows = string.Join("", appointments.Select(a =>
                        $"""
                        <tr>
                            <td>{System.Net.WebUtility.HtmlEncode(
                                (a.Student?.ApplicationUser?.FirstName ?? "") + " " +
                                (a.Student?.ApplicationUser?.LastName ?? ""))}</td>
                            <td>{a.AppointmentDate:HH:mm}</td>
                            <td>{(a.Status == AppointmentStatus.Approved ? "Onaylandı" : "Bekliyor")}</td>
                            <td>{System.Net.WebUtility.HtmlEncode(a.Description ?? "")}</td>
                        </tr>
                        """));

                    if (appointments.Count == 0)
                    {
                        rows = """
                            <tr>
                                <td colspan="4">Yarın için randevu bulunmuyor.</td>
                            </tr>
                            """;
                    }

                    var body = $"""
                        <h2>Yarınki Randevu Programınız</h2>
                        <p>{tomorrow:dd.MM.yyyy} tarihli randevularınız:</p>
                        <table border="1" cellpadding="6" cellspacing="0">
                            <tr>
                                <th>Öğrenci</th>
                                <th>Saat</th>
                                <th>Durum</th>
                                <th>Açıklama</th>
                            </tr>
                            {rows}
                        </table>
                        """;

                    await emailSender.SendEmailAsync(
                        email,
                        "Yarınki Randevu Programınız",
                        body,
                        cancellationToken);

                    advisor.LastDailyScheduleEmailSentDate = DateTime.Today;

                    await context.SaveChangesAsync(cancellationToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(
                        ex,
                        "Danışmana günlük randevu e-postası gönderilemedi. Danışman ID: {Id}",
                        advisor.Id);
                }
            }
        }
    }
}
