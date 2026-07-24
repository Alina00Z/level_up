using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace backend.Migrations
{
    /// <inheritdoc />
    public partial class AddTopicCompletionRules : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "AttendanceCompleted",
                table: "StudentTopicProgresses",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "HomeworkCompleted",
                table: "StudentTopicProgresses",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsManuallyCompleted",
                table: "StudentTopicProgresses",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "ManualComment",
                table: "StudentTopicProgresses",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "UpdatedAt",
                table: "StudentTopicProgresses",
                type: "timestamp with time zone",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<int>(
                name: "CompletionRule",
                table: "CourseTopics",
                type: "integer",
                nullable: false,
                defaultValue: 1);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AttendanceCompleted",
                table: "StudentTopicProgresses");

            migrationBuilder.DropColumn(
                name: "HomeworkCompleted",
                table: "StudentTopicProgresses");

            migrationBuilder.DropColumn(
                name: "IsManuallyCompleted",
                table: "StudentTopicProgresses");

            migrationBuilder.DropColumn(
                name: "ManualComment",
                table: "StudentTopicProgresses");

            migrationBuilder.DropColumn(
                name: "UpdatedAt",
                table: "StudentTopicProgresses");

            migrationBuilder.DropColumn(
                name: "CompletionRule",
                table: "CourseTopics");
        }
    }
}
