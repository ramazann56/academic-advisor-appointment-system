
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
    }
}
