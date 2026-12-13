using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SmartHR.API.Migrations
{
    /// <inheritdoc />
    public partial class AddTokenVersionAndMandatoryTasks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsMandatory",
                table: "onboardingtasks",
                type: "tinyint(1)",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "TokenVersion",
                table: "admins",
                type: "int",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsMandatory",
                table: "onboardingtasks");

            migrationBuilder.DropColumn(
                name: "TokenVersion",
                table: "admins");
        }
    }
}
