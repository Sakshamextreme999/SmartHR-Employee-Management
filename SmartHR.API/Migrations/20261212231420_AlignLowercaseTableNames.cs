using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SmartHR.API.Migrations
{
    /// <summary>
    /// Aligns databases created by the historical PascalCase migrations with
    /// the lowercase table names used by the current model and the live schema.
    ///
    /// Existing databases already use lowercase names, so these statements are
    /// no-ops there. Fresh databases created from the historical migrations
    /// still have PascalCase names and are renamed here.
    /// </summary>
    public partial class AlignLowercaseTableNames : Migration
    {
        private const string ProcedureName = "__SmartHR_AlignLowercaseTables";

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                $"DROP PROCEDURE IF EXISTS `{ProcedureName}`;");

            migrationBuilder.Sql($"""
                CREATE PROCEDURE `{ProcedureName}`()
                BEGIN
                    IF EXISTS (
                        SELECT 1
                        FROM information_schema.TABLES
                        WHERE TABLE_SCHEMA = DATABASE()
                          AND BINARY TABLE_NAME = 'Admins'
                    )
                    AND NOT EXISTS (
                        SELECT 1
                        FROM information_schema.TABLES
                        WHERE TABLE_SCHEMA = DATABASE()
                          AND BINARY TABLE_NAME = 'admins'
                    ) THEN
                        RENAME TABLE `Admins` TO `admins`;
                    END IF;

                    IF EXISTS (
                        SELECT 1
                        FROM information_schema.TABLES
                        WHERE TABLE_SCHEMA = DATABASE()
                          AND BINARY TABLE_NAME = 'Departments'
                    )
                    AND NOT EXISTS (
                        SELECT 1
                        FROM information_schema.TABLES
                        WHERE TABLE_SCHEMA = DATABASE()
                          AND BINARY TABLE_NAME = 'departments'
                    ) THEN
                        RENAME TABLE `Departments` TO `departments`;
                    END IF;

                    IF EXISTS (
                        SELECT 1
                        FROM information_schema.TABLES
                        WHERE TABLE_SCHEMA = DATABASE()
                          AND BINARY TABLE_NAME = 'Employees'
                    )
                    AND NOT EXISTS (
                        SELECT 1
                        FROM information_schema.TABLES
                        WHERE TABLE_SCHEMA = DATABASE()
                          AND BINARY TABLE_NAME = 'employees'
                    ) THEN
                        RENAME TABLE `Employees` TO `employees`;
                    END IF;
                END
                """);

            migrationBuilder.Sql($"CALL `{ProcedureName}`();");

            migrationBuilder.Sql(
                $"DROP PROCEDURE IF EXISTS `{ProcedureName}`;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Intentionally left as a no-op. Reverting this baseline must not
            // rename live lowercase tables back to PascalCase.
        }
    }
}
