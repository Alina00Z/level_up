using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace backend.Migrations
{
    /// <inheritdoc />
    public partial class RefactorLearningContentToTopics : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_HomeworkAssignments_SessionId",
                table: "HomeworkAssignments");

            migrationBuilder.AddColumn<int>(
                name: "CourseTopicId",
                table: "HomeworkAssignments",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "LessonStudentText",
                table: "CourseTopics",
                type: "character varying(16000)",
                maxLength: 16000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "LessonTeacherText",
                table: "CourseTopics",
                type: "character varying(16000)",
                maxLength: 16000,
                nullable: true);

            migrationBuilder.Sql(
                """
                UPDATE "HomeworkAssignments" AS ha
                SET "CourseTopicId" = s."CourseTopicId"
                FROM "Sessions" AS s
                WHERE s."Id" = ha."SessionId";
                """);

            migrationBuilder.Sql(
                """
                UPDATE "CourseTopics" AS ct
                SET
                    "LessonTeacherText" = src."LessonTeacherText",
                    "LessonStudentText" = src."LessonStudentText"
                FROM (
                    SELECT DISTINCT ON (s."CourseTopicId")
                        s."CourseTopicId",
                        s."LessonTeacherText",
                        s."LessonStudentText",
                        s."StartTime"
                    FROM "Sessions" AS s
                    WHERE (s."LessonTeacherText" IS NOT NULL AND s."LessonTeacherText" <> '')
                       OR (s."LessonStudentText" IS NOT NULL AND s."LessonStudentText" <> '')
                    ORDER BY s."CourseTopicId", s."StartTime" DESC
                ) AS src
                WHERE ct."Id" = src."CourseTopicId";
                """);

            migrationBuilder.Sql(
                """
                UPDATE "HomeworkAssignments"
                SET "CourseTopicId" = (
                    SELECT s."CourseTopicId"
                    FROM "Sessions" AS s
                    WHERE s."Id" = "HomeworkAssignments"."SessionId"
                )
                WHERE "CourseTopicId" IS NULL;
                """);

            migrationBuilder.AlterColumn<int>(
                name: "CourseTopicId",
                table: "HomeworkAssignments",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true);

            migrationBuilder.CreateTable(
                name: "GroupHomeworkAssignments",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    GroupId = table.Column<int>(type: "integer", nullable: false),
                    HomeworkAssignmentId = table.Column<int>(type: "integer", nullable: false),
                    DueDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GroupHomeworkAssignments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_GroupHomeworkAssignments_Groups_GroupId",
                        column: x => x.GroupId,
                        principalTable: "Groups",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_GroupHomeworkAssignments_HomeworkAssignments_HomeworkAssign~",
                        column: x => x.HomeworkAssignmentId,
                        principalTable: "HomeworkAssignments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.Sql(
                """
                INSERT INTO "GroupHomeworkAssignments" ("GroupId", "HomeworkAssignmentId", "DueDate", "CreatedAt", "UpdatedAt")
                SELECT
                    s."GroupId",
                    ha."Id",
                    ha."DueDate",
                    NOW(),
                    NOW()
                FROM "HomeworkAssignments" AS ha
                INNER JOIN "Sessions" AS s ON s."Id" = ha."SessionId";
                """);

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

            migrationBuilder.CreateIndex(
                name: "IX_HomeworkAssignments_CourseTopicId",
                table: "HomeworkAssignments",
                column: "CourseTopicId");

            migrationBuilder.CreateIndex(
                name: "IX_HomeworkAssignments_SessionId",
                table: "HomeworkAssignments",
                column: "SessionId");

            migrationBuilder.CreateIndex(
                name: "IX_GroupHomeworkAssignments_GroupId_HomeworkAssignmentId",
                table: "GroupHomeworkAssignments",
                columns: new[] { "GroupId", "HomeworkAssignmentId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_GroupHomeworkAssignments_HomeworkAssignmentId",
                table: "GroupHomeworkAssignments",
                column: "HomeworkAssignmentId");

            migrationBuilder.AddForeignKey(
                name: "FK_HomeworkAssignments_CourseTopics_CourseTopicId",
                table: "HomeworkAssignments",
                column: "CourseTopicId",
                principalTable: "CourseTopics",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_HomeworkAssignments_CourseTopics_CourseTopicId",
                table: "HomeworkAssignments");

            migrationBuilder.DropTable(
                name: "GroupHomeworkAssignments");

            migrationBuilder.DropIndex(
                name: "IX_HomeworkAssignments_CourseTopicId",
                table: "HomeworkAssignments");

            migrationBuilder.DropIndex(
                name: "IX_HomeworkAssignments_SessionId",
                table: "HomeworkAssignments");

            migrationBuilder.DropColumn(
                name: "CourseTopicId",
                table: "HomeworkAssignments");

            migrationBuilder.DropColumn(
                name: "LessonStudentText",
                table: "CourseTopics");

            migrationBuilder.DropColumn(
                name: "LessonTeacherText",
                table: "CourseTopics");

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

            migrationBuilder.CreateIndex(
                name: "IX_HomeworkAssignments_SessionId",
                table: "HomeworkAssignments",
                column: "SessionId",
                unique: true);
        }
    }
}
