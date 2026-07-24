using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace backend.Migrations
{
    /// <inheritdoc />
    public partial class UpdateSessionScheduleAndWorkbook : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "SessionDate",
                table: "Sessions",
                newName: "StartTime");

            migrationBuilder.AddColumn<DateTime>(
                name: "EndTime",
                table: "Sessions",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.Sql(
                "UPDATE \"Sessions\" SET \"EndTime\" = \"StartTime\" + interval '1 hour' WHERE \"EndTime\" IS NULL;");

            migrationBuilder.AlterColumn<DateTime>(
                name: "EndTime",
                table: "Sessions",
                type: "timestamp with time zone",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true);

            migrationBuilder.AddColumn<string>(
                name: "HomeworkStudentText",
                table: "Sessions",
                type: "character varying(4000)",
                maxLength: 4000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "HomeworkTeacherText",
                table: "Sessions",
                type: "character varying(4000)",
                maxLength: 4000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "LessonStudentText",
                table: "Sessions",
                type: "character varying(4000)",
                maxLength: 4000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "LessonTeacherText",
                table: "Sessions",
                type: "character varying(4000)",
                maxLength: 4000,
                nullable: true);

            migrationBuilder.Sql(
                "UPDATE \"Sessions\" SET \"LessonTeacherText\" = \"Notes\" WHERE \"Notes\" IS NOT NULL;");

            migrationBuilder.DropColumn(
                name: "Notes",
                table: "Sessions");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Sessions_Time_Range",
                table: "Sessions",
                sql: "\"EndTime\" > \"StartTime\"");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Sessions_Time_Range",
                table: "Sessions");

            migrationBuilder.AddColumn<string>(
                name: "Notes",
                table: "Sessions",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.Sql(
                "UPDATE \"Sessions\" SET \"Notes\" = left(\"LessonTeacherText\", 1000) WHERE \"LessonTeacherText\" IS NOT NULL;");

            migrationBuilder.DropColumn(
                name: "EndTime",
                table: "Sessions");

            migrationBuilder.DropColumn(
                name: "HomeworkStudentText",
                table: "Sessions");

            migrationBuilder.DropColumn(
                name: "HomeworkTeacherText",
                table: "Sessions");

            migrationBuilder.DropColumn(
                name: "LessonStudentText",
                table: "Sessions");

            migrationBuilder.DropColumn(
                name: "LessonTeacherText",
                table: "Sessions");

            migrationBuilder.RenameColumn(
                name: "StartTime",
                table: "Sessions",
                newName: "SessionDate");
        }
    }
}
