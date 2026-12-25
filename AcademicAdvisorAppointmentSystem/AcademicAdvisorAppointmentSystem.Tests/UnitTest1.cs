
using System.Security.Claims;
using AcademicAdvisorAppointmentSystem.Controllers;
using AcademicAdvisorAppointmentSystem.Data;
using AcademicAdvisorAppointmentSystem.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace AcademicAdvisorAppointmentSystem.Tests;

public class UnitTest1
{
    private static ApplicationDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new ApplicationDbContext(options);
    }

    private static AdvisorController CreateController(
        ApplicationDbContext context)
    {
        var userStore = Mock.Of<IUserStore<ApplicationUser>>();

        var userManager = new Mock<UserManager<ApplicationUser>>(
            userStore, null, null, null, null, null, null, null, null);

        userManager
            .Setup(x => x.GetUserId(It.IsAny<ClaimsPrincipal>()))
            .Returns("advisor-user-1");

        var httpContext = new DefaultHttpContext();

        var controller = new AdvisorController(context, userManager.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = httpContext
            },
            TempData = new TempDataDictionary(
                httpContext,
                Mock.Of<ITempDataProvider>())
        };

        return controller;
    }

    [Fact]
    public async Task CreateAvailability_WithValidDates_CreatesAvailability()
    {
        using var context = CreateDbContext();

        context.Advisors.Add(new Advisor
        {
            Id = 1,
            ApplicationUserId = "advisor-user-1"
        });

        await context.SaveChangesAsync();

        var controller = CreateController(context);

        var startTime = DateTime.Now.AddDays(2).Date.AddHours(10);
        var endTime = startTime.AddHours(2);

        var result = await controller.CreateAvailability(startTime, endTime);

        var redirect = Assert.IsType<RedirectToActionResult>(result);

        Assert.Equal("Availability", redirect.ActionName);
        Assert.Equal(1, await context.Availabilities.CountAsync());

        var availability = await context.Availabilities.FirstAsync();

        Assert.Equal(startTime, availability.StartTime);
        Assert.Equal(endTime, availability.EndTime);
        Assert.True(availability.IsActive);
    }

    [Fact]
    public async Task CreateAvailability_WithOverlappingDates_RejectsAvailability()
    {
        using var context = CreateDbContext();

        context.Advisors.Add(new Advisor
        {
            Id = 1,
            ApplicationUserId = "advisor-user-1"
        });

        var existingStart = DateTime.Now.AddDays(2).Date.AddHours(10);

        context.Availabilities.Add(new Availability
        {
            AdvisorId = 1,
            StartTime = existingStart,
            EndTime = existingStart.AddHours(2),
            IsActive = true
        });

        await context.SaveChangesAsync();

        var controller = CreateController(context);

        var result = await controller.CreateAvailability(
            existingStart.AddHours(1),
            existingStart.AddHours(3));

        var redirect = Assert.IsType<RedirectToActionResult>(result);

        Assert.Equal("Availability", redirect.ActionName);
        Assert.Equal(1, await context.Availabilities.CountAsync());

        Assert.Equal(
            "Bu saat aralığı mevcut bir müsaitlikle çakışıyor.",
            controller.TempData["Error"]);
    }

    [Fact]
    public async Task CreateAvailability_WithPastDate_RejectsAvailability()
    {
        using var context = CreateDbContext();

        context.Advisors.Add(new Advisor
        {
            Id = 1,
            ApplicationUserId = "advisor-user-1"
        });

        await context.SaveChangesAsync();

        var controller = CreateController(context);

        var startTime = DateTime.Now.AddDays(-1);
        var endTime = startTime.AddHours(2);

        var result = await controller.CreateAvailability(startTime, endTime);

        var redirect = Assert.IsType<RedirectToActionResult>(result);

        Assert.Equal("Availability", redirect.ActionName);
        Assert.Equal(0, await context.Availabilities.CountAsync());

        Assert.Equal(
            "Geçerli bir gelecek tarih ve saat aralığı giriniz.",
            controller.TempData["Error"]);
    }

    [Fact]
    public async Task ApproveAppointment_WithPendingAppointment_ChangesStatusToApproved()
    {
        using var context = CreateDbContext();

        context.Advisors.Add(new Advisor
        {
            Id = 1,
            ApplicationUserId = "advisor-user-1"
        });

        context.Appointments.Add(new Appointment
        {
            Id = 1,
            StudentId = 1,
            AdvisorId = 1,
            AvailabilityId = 1,
            AppointmentDate = DateTime.Now.AddDays(2),
            Status = AppointmentStatus.Pending
        });

        await context.SaveChangesAsync();

        var controller = CreateController(context);

        var result = await controller.ApproveAppointment(1);

        Assert.IsType<RedirectToActionResult>(result);

        var appointment = await context.Appointments.FindAsync(1);
        Assert.Equal(AppointmentStatus.Approved, appointment!.Status);
    }

    [Fact]
    public async Task RejectAppointment_WithPendingAppointment_ChangesStatusToRejected()
    {
        using var context = CreateDbContext();

        context.Advisors.Add(new Advisor
        {
            Id = 1,
            ApplicationUserId = "advisor-user-1"
        });

        context.Appointments.Add(new Appointment
        {
            Id = 1,
            StudentId = 1,
            AdvisorId = 1,
            AvailabilityId = 1,
            AppointmentDate = DateTime.Now.AddDays(2),
            Status = AppointmentStatus.Pending
        });

        await context.SaveChangesAsync();

        var controller = CreateController(context);

        var result = await controller.RejectAppointment(1);

        Assert.IsType<RedirectToActionResult>(result);

        var appointment = await context.Appointments.FindAsync(1);
        Assert.Equal(AppointmentStatus.Rejected, appointment!.Status);
    }

    [Fact]
    public async Task BookAppointment_WithAvailableSlot_CreatesPendingAppointment()
    {
        using var context = CreateDbContext();

        context.Students.Add(new Student
{
    Id = 1,
    ApplicationUserId = "student-user-1",
    DepartmentId = 1,
    AdvisorId = 1
});

context.Advisors.Add(new Advisor
{
    Id = 1,
    ApplicationUserId = "advisor-user-1",
    DepartmentId = 1
});

        var startTime = DateTime.Now.AddDays(2);

        context.Availabilities.Add(new Availability
        {
            Id = 1,
            AdvisorId = 1,
            StartTime = startTime,
            EndTime = startTime.AddHours(1),
            IsActive = true
        });

        await context.SaveChangesAsync();

        var controller = CreateStudentController(context);

        var result = await controller.BookAppointment(1, "Test randevu talebi");

        Assert.IsType<RedirectToActionResult>(result);

        var appointment = await context.Appointments.FirstAsync();

        Assert.Equal(1, appointment.StudentId);
        Assert.Equal(1, appointment.AvailabilityId);
        Assert.Equal(AppointmentStatus.Pending, appointment.Status);
        Assert.Equal("Test randevu talebi", appointment.Description);
    }

    [Fact]
    public async Task CancelAppointment_WithFuturePendingAppointment_ChangesStatusToCancelled()
    {
        using var context = CreateDbContext();

        context.Students.Add(new Student
        {
            Id = 1,
            ApplicationUserId = "student-user-1"
        });

        context.Appointments.Add(new Appointment
        {
            Id = 1,
            StudentId = 1,
            AdvisorId = 1,
            AvailabilityId = 1,
            AppointmentDate = DateTime.Now.AddDays(2),
            Status = AppointmentStatus.Pending
        });

        await context.SaveChangesAsync();

        var controller = CreateStudentController(context);

        var result = await controller.CancelAppointment(1);

        Assert.IsType<RedirectToActionResult>(result);

        var appointment = await context.Appointments.FindAsync(1);

        Assert.Equal(AppointmentStatus.Cancelled, appointment!.Status);
        Assert.Equal(
            "Randevunuz başarıyla iptal edildi.",
            controller.TempData["Success"]);
    }

    private static StudentController CreateStudentController(
        ApplicationDbContext context)
    {
        var userStore = Mock.Of<IUserStore<ApplicationUser>>();

        var userManager = new Mock<UserManager<ApplicationUser>>(
            userStore, null, null, null, null, null, null, null, null);

        userManager
            .Setup(x => x.GetUserId(It.IsAny<ClaimsPrincipal>()))
            .Returns("student-user-1");

        var httpContext = new DefaultHttpContext();

        var controller = new StudentController(context, userManager.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = httpContext
            },
            TempData = new TempDataDictionary(
                httpContext,
                Mock.Of<ITempDataProvider>())
        };

        return controller;
    }

    [Fact]
    public async Task CancelAppointment_WithAnotherStudentsAppointment_DoesNotCancelIt()
    {
        using var context = CreateDbContext();

        context.Students.Add(new Student
        {
            Id = 1,
            ApplicationUserId = "student-user-1"
        });

        context.Students.Add(new Student
        {
            Id = 2,
            ApplicationUserId = "student-user-2"
        });

        context.Appointments.Add(new Appointment
        {
            Id = 1,
            StudentId = 2,
            AdvisorId = 1,
            AvailabilityId = 1,
            AppointmentDate = DateTime.Now.AddDays(2),
            Status = AppointmentStatus.Pending
        });

        await context.SaveChangesAsync();

        var controller = CreateStudentController(context);

        var result = await controller.CancelAppointment(1);

        Assert.IsType<RedirectToActionResult>(result);

        var appointment = await context.Appointments.FindAsync(1);

        Assert.Equal(AppointmentStatus.Pending, appointment!.Status);
        Assert.Equal(
            "İptal edilebilir randevu bulunamadı.",
            controller.TempData["Error"]);
    }

    [Fact]
    public async Task BookAppointment_WithAlreadyBookedSlot_DoesNotCreateSecondAppointment()
    {
        using var context = CreateDbContext();

        context.Students.Add(new Student
{
    Id = 1,
    ApplicationUserId = "student-user-1",
    DepartmentId = 1,
 AdvisorId = 1
});

context.Advisors.Add(new Advisor
{
    Id = 1,
    ApplicationUserId = "advisor-user-1",
    DepartmentId = 1
});

        var startTime = DateTime.Now.AddDays(2);

        context.Availabilities.Add(new Availability
        {
            Id = 1,
            AdvisorId = 1,
            StartTime = startTime,
            EndTime = startTime.AddHours(1),
            IsActive = true
        });

        context.Appointments.Add(new Appointment
        {
            Id = 1,
            StudentId = 2,
            AdvisorId = 1,
            AvailabilityId = 1,
            AppointmentDate = startTime,
            Status = AppointmentStatus.Pending
        });

        await context.SaveChangesAsync();

        var controller = CreateStudentController(context);

        var result = await controller.BookAppointment(1, "İkinci randevu");

        Assert.IsType<RedirectToActionResult>(result);

        Assert.Equal(1, await context.Appointments.CountAsync());

        Assert.Equal(
            "Bu saat için zaten bir randevu talebi bulunuyor.",
            controller.TempData["Error"]);
    }

}
