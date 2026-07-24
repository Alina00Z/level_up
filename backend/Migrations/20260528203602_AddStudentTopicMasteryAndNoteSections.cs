using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace backend.Migrations
{
    /// <inheritdoc />
    public partial class AddStudentTopicMasteryAndNoteSections : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "MasteryLevel",
                table: "StudentTopicProgresses",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "DifficultText",
                table: "StudentTopicNotes",
                type: "character varying(8000)",
                maxLength: 8000,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Notes",
                table: "StudentTopicNotes",
                type: "character varying(16000)",
                maxLength: 16000,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "UnderstoodText",
                table: "StudentTopicNotes",
                type: "character varying(8000)",
                maxLength: 8000,
                nullable: false,
                defaultValue: "");

            migrationBuilder.Sql(
                "UPDATE \"StudentTopicNotes\" SET \"Notes\" = COALESCE(\"Content\", '') WHERE \"Notes\" = '';");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "MasteryLevel",
                table: "StudentTopicProgresses");

            migrationBuilder.DropColumn(
                name: "DifficultText",
                table: "StudentTopicNotes");

            migrationBuilder.DropColumn(
                name: "Notes",
                table: "StudentTopicNotes");

            migrationBuilder.DropColumn(
                name: "UnderstoodText",
                table: "StudentTopicNotes");
        }
    }
}
