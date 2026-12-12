
using AcademicAdvisorAppointmentSystem.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace AcademicAdvisorAppointmentSystem.Data
{
    public class ApplicationDbContext(
        DbContextOptions<ApplicationDbContext> options)
        : IdentityDbContext<ApplicationUser>(options)
    {
        public DbSet<Student> Students { get; set; }
        public DbSet<Advisor> Advisors { get; set; }
        public DbSet<Availability> Availabilities { get; set; }
        public DbSet<Appointment> Appointments { get; set; }

        // Yeni fakülte ve bölüm tabloları
        public DbSet<Faculty> Faculties { get; set; }
        public DbSet<Department> Departments { get; set; }

        
        public DbSet<AcademicStructureRequest> AcademicStructureRequests { get; set; }
        public DbSet<Announcement> Announcements { get; set; }
        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<Student>()
                .HasOne(s => s.ApplicationUser)
                .WithOne()
                .HasForeignKey<Student>(s => s.ApplicationUserId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Student>()
               .HasOne(s => s.Department)
               .WithMany()
               .HasForeignKey(s => s.DepartmentId)
               .OnDelete(DeleteBehavior.Restrict);

            // Danışmanın bölüm ilişkisi
            builder.Entity<Advisor>()
                .HasOne(a => a.DepartmentInfo)
                .WithMany()
                .HasForeignKey(a => a.DepartmentId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Advisor>()
                .HasOne(a => a.ApplicationUser)
                .WithOne()
                .HasForeignKey<Advisor>(a => a.ApplicationUserId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Availability>()
                .HasOne(a => a.Advisor)
                .WithMany()
                .HasForeignKey(a => a.AdvisorId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Appointment>()
                .HasOne(a => a.Student)
                .WithMany()
                .HasForeignKey(a => a.StudentId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Appointment>()
                .HasOne(a => a.Advisor)
                .WithMany()
                .HasForeignKey(a => a.AdvisorId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Appointment>()
                .HasOne(a => a.Availability)
                .WithMany()
                .HasForeignKey(a => a.AvailabilityId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Appointment>()
                .HasIndex(a => new { a.AvailabilityId, a.AppointmentDate })
                .IsUnique()
                .HasFilter("[Status] IN (0, 1)");

            // Bir fakültenin birden fazla bölümü olabilir.
            builder.Entity<Department>()
                .HasOne(d => d.Faculty)
                .WithMany(f => f.Departments)
                .HasForeignKey(d => d.FacultyId)
                .OnDelete(DeleteBehavior.Restrict);

            // Aynı fakülte içinde bölüm adı tekrar edemez.
            builder.Entity<Department>()
                .HasIndex(d => new { d.FacultyId, d.Name })
                .IsUnique();

            // Fakülte adları benzersiz olmalıdır.
            builder.Entity<Faculty>()
                .HasIndex(f => f.Name)
                .IsUnique();

            // Bir danışman birden fazla duyuru paylaşabilir.
            builder.Entity<Announcement>()
                .HasOne(a => a.Advisor)
                .WithMany(a => a.Announcements)
                .HasForeignKey(a => a.AdvisorId)
                .OnDelete(DeleteBehavior.Restrict);

        }
    }
}
