using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace backend.Migrations
{
    /// <inheritdoc />
    public partial class AddHomeworkCodeFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AnswerCode",
                table: "HomeworkSubmissions",
                type: "character varying(16000)",
                maxLength: 16000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CodeLanguage",
                table: "HomeworkAssignments",
                type: "character varying(80)",
                maxLength: 80,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "StarterCode",
                table: "HomeworkAssignments",
                type: "character varying(8000)",
                maxLength: 8000,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AnswerCode",
                table: "HomeworkSubmissions");

            migrationBuilder.DropColumn(
                name: "CodeLanguage",
                table: "HomeworkAssignments");

            migrationBuilder.DropColumn(
                name: "StarterCode",
                table: "HomeworkAssignments");
        }
    }
}
