using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace backend.Migrations
{
    /// <inheritdoc />
    public partial class MoveLearningContentToCourseTopicStep1 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_HomeworkAssignments_Sessions_SessionId",
                table: "HomeworkAssignments");

            migrationBuilder.AlterColumn<int>(
                name: "CompletionRule",
                table: "CourseTopics",
                type: "integer",
                nullable: false,
                defaultValue: 3,
                oldClrType: typeof(int),
                oldType: "integer",
                oldDefaultValue: 1);

            migrationBuilder.AddForeignKey(
                name: "FK_HomeworkAssignments_Sessions_SessionId",
                table: "HomeworkAssignments",
                column: "SessionId",
                principalTable: "Sessions",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_HomeworkAssignments_Sessions_SessionId",
                table: "HomeworkAssignments");

            migrationBuilder.AlterColumn<int>(
                name: "CompletionRule",
                table: "CourseTopics",
                type: "integer",
                nullable: false,
                defaultValue: 1,
                oldClrType: typeof(int),
                oldType: "integer",
                oldDefaultValue: 3);

            migrationBuilder.AddForeignKey(
                name: "FK_HomeworkAssignments_Sessions_SessionId",
                table: "HomeworkAssignments",
                column: "SessionId",
                principalTable: "Sessions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
