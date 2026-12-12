using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AcademicAdvisorAppointmentSystem.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddAdvisorDepartment : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "DepartmentId",
                table: "Advisors",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Advisors_DepartmentId",
                table: "Advisors",
                column: "DepartmentId");

            migrationBuilder.AddForeignKey(
                name: "FK_Advisors_Departments_DepartmentId",
                table: "Advisors",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Advisors_Departments_DepartmentId",
                table: "Advisors");

            migrationBuilder.DropIndex(
                name: "IX_Advisors_DepartmentId",
                table: "Advisors");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "Advisors");
        }
    }
}
