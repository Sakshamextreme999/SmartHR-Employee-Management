using System;
using Microsoft.EntityFrameworkCore.Migrations;
using MySql.EntityFrameworkCore.Metadata;

#nullable disable

namespace SmartHR.API.Migrations
{
    /// <inheritdoc />
    public partial class AddRolesAndOnboarding : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Address",
                table: "employees",
                type: "varchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "CreatedAt",
                table: "employees",
                type: "datetime(6)",
                nullable: false,
                defaultValueSql: "CURRENT_TIMESTAMP(6)");

            migrationBuilder.AddColumn<string>(
                name: "EmergencyContactName",
                table: "employees",
                type: "varchar(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "EmergencyContactPhone",
                table: "employees",
                type: "varchar(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "EmploymentType",
                table: "employees",
                type: "varchar(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "HireDate",
                table: "employees",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "HrAdminId",
                table: "employees",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "JobTitle",
                table: "employees",
                type: "varchar(120)",
                maxLength: 120,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ManagerId",
                table: "employees",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "OnboardingStatus",
                table: "employees",
                type: "varchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "NotStarted");

            migrationBuilder.AddColumn<DateTime>(
                name: "UpdatedAt",
                table: "employees",
                type: "datetime(6)",
                nullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Email",
                table: "admins",
                type: "varchar(256)",
                maxLength: 256,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "longtext");

            migrationBuilder.AddColumn<DateTime>(
                name: "CreatedAt",
                table: "admins",
                type: "datetime(6)",
                nullable: false,
                defaultValueSql: "CURRENT_TIMESTAMP(6)");

            migrationBuilder.AddColumn<int>(
                name: "CreatedByAdminId",
                table: "admins",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FullName",
                table: "admins",
                type: "varchar(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsActive",
                table: "admins",
                type: "tinyint(1)",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "LastLoginAt",
                table: "admins",
                type: "datetime(6)",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "MustChangePassword",
                table: "admins",
                type: "tinyint(1)",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "Role",
                table: "admins",
                type: "varchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "SuperAdmin");

            migrationBuilder.CreateTable(
                name: "onboardingtasks",
                columns: table => new
                {
                    OnboardingTaskId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    EmployeeId = table.Column<int>(type: "int", nullable: false),
                    Title = table.Column<string>(type: "varchar(150)", maxLength: 150, nullable: false),
                    Category = table.Column<string>(type: "varchar(50)", maxLength: 50, nullable: false),
                    IsVerified = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    VerifiedByAdminId = table.Column<int>(type: "int", nullable: true),
                    VerifiedAt = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    Notes = table.Column<string>(type: "varchar(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP(6)")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_onboardingtasks", x => x.OnboardingTaskId);
                    table.ForeignKey(
                        name: "FK_onboardingtasks_admins_VerifiedByAdminId",
                        column: x => x.VerifiedByAdminId,
                        principalTable: "admins",
                        principalColumn: "AdminId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_onboardingtasks_employees_EmployeeId",
                        column: x => x.EmployeeId,
                        principalTable: "employees",
                        principalColumn: "EmployeeId",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_employees_HrAdminId",
                table: "employees",
                column: "HrAdminId");

            migrationBuilder.CreateIndex(
                name: "IX_employees_ManagerId",
                table: "employees",
                column: "ManagerId");

            migrationBuilder.CreateIndex(
                name: "IX_admins_CreatedByAdminId",
                table: "admins",
                column: "CreatedByAdminId");

            migrationBuilder.CreateIndex(
                name: "IX_admins_Email",
                table: "admins",
                column: "Email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_onboardingtasks_EmployeeId",
                table: "onboardingtasks",
                column: "EmployeeId");

            migrationBuilder.CreateIndex(
                name: "IX_onboardingtasks_VerifiedByAdminId",
                table: "onboardingtasks",
                column: "VerifiedByAdminId");

            migrationBuilder.AddForeignKey(
                name: "FK_admins_admins_CreatedByAdminId",
                table: "admins",
                column: "CreatedByAdminId",
                principalTable: "admins",
                principalColumn: "AdminId",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_employees_admins_HrAdminId",
                table: "employees",
                column: "HrAdminId",
                principalTable: "admins",
                principalColumn: "AdminId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_employees_employees_ManagerId",
                table: "employees",
                column: "ManagerId",
                principalTable: "employees",
                principalColumn: "EmployeeId",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_admins_admins_CreatedByAdminId",
                table: "admins");

            migrationBuilder.DropForeignKey(
                name: "FK_employees_admins_HrAdminId",
                table: "employees");

            migrationBuilder.DropForeignKey(
                name: "FK_employees_employees_ManagerId",
                table: "employees");

            migrationBuilder.DropTable(
                name: "onboardingtasks");

            migrationBuilder.DropIndex(
                name: "IX_employees_HrAdminId",
                table: "employees");

            migrationBuilder.DropIndex(
                name: "IX_employees_ManagerId",
                table: "employees");

            migrationBuilder.DropIndex(
                name: "IX_admins_CreatedByAdminId",
                table: "admins");

            migrationBuilder.DropIndex(
                name: "IX_admins_Email",
                table: "admins");

            migrationBuilder.DropColumn(
                name: "Address",
                table: "employees");

            migrationBuilder.DropColumn(
                name: "CreatedAt",
                table: "employees");

            migrationBuilder.DropColumn(
                name: "EmergencyContactName",
                table: "employees");

            migrationBuilder.DropColumn(
                name: "EmergencyContactPhone",
                table: "employees");

            migrationBuilder.DropColumn(
                name: "EmploymentType",
                table: "employees");

            migrationBuilder.DropColumn(
                name: "HireDate",
                table: "employees");

            migrationBuilder.DropColumn(
                name: "HrAdminId",
                table: "employees");

            migrationBuilder.DropColumn(
                name: "JobTitle",
                table: "employees");

            migrationBuilder.DropColumn(
                name: "ManagerId",
                table: "employees");

            migrationBuilder.DropColumn(
                name: "OnboardingStatus",
                table: "employees");

            migrationBuilder.DropColumn(
                name: "UpdatedAt",
                table: "employees");

            migrationBuilder.DropColumn(
                name: "CreatedAt",
                table: "admins");

            migrationBuilder.DropColumn(
                name: "CreatedByAdminId",
                table: "admins");

            migrationBuilder.DropColumn(
                name: "FullName",
                table: "admins");

            migrationBuilder.DropColumn(
                name: "IsActive",
                table: "admins");

            migrationBuilder.DropColumn(
                name: "LastLoginAt",
                table: "admins");

            migrationBuilder.DropColumn(
                name: "MustChangePassword",
                table: "admins");

            migrationBuilder.DropColumn(
                name: "Role",
                table: "admins");

            migrationBuilder.AlterColumn<string>(
                name: "Email",
                table: "admins",
                type: "longtext",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "varchar(256)",
                oldMaxLength: 256);
        }
    }
}
