using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AcademicAdvisorAppointmentSystem.Data.Migrations
{
    /// <inheritdoc />
    public partial class AllowRebookingAfterCancellation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Appointments_AvailabilityId_AppointmentDate",
                table: "Appointments");

            migrationBuilder.CreateIndex(
                name: "IX_Appointments_AvailabilityId_AppointmentDate",
                table: "Appointments",
                columns: new[] { "AvailabilityId", "AppointmentDate" },
                unique: true,
                filter: "[Status] IN (0, 1)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Appointments_AvailabilityId_AppointmentDate",
                table: "Appointments");

            migrationBuilder.CreateIndex(
                name: "IX_Appointments_AvailabilityId_AppointmentDate",
                table: "Appointments",
                columns: new[] { "AvailabilityId", "AppointmentDate" },
                unique: true);
        }
    }
}
