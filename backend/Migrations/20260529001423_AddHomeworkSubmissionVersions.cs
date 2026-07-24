using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace backend.Migrations
{
    /// <inheritdoc />
    public partial class AddHomeworkSubmissionVersions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "HomeworkSubmissionVersions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    HomeworkSubmissionId = table.Column<int>(type: "integer", nullable: false),
                    VersionNumber = table.Column<int>(type: "integer", nullable: false),
                    AnswerText = table.Column<string>(type: "character varying(8000)", maxLength: 8000, nullable: true),
                    AnswerCode = table.Column<string>(type: "character varying(16000)", maxLength: 16000, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HomeworkSubmissionVersions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_HomeworkSubmissionVersions_HomeworkSubmissions_HomeworkSubm~",
                        column: x => x.HomeworkSubmissionId,
                        principalTable: "HomeworkSubmissions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_HomeworkSubmissionVersions_HomeworkSubmissionId_VersionNumb~",
                table: "HomeworkSubmissionVersions",
                columns: new[] { "HomeworkSubmissionId", "VersionNumber" },
                unique: true);

            migrationBuilder.Sql("""
                INSERT INTO "HomeworkSubmissionVersions"
                    ("HomeworkSubmissionId", "VersionNumber", "AnswerText", "AnswerCode", "CreatedAt")
                SELECT
                    "Id",
                    "AttemptNumber",
                    "AnswerText",
                    "AnswerCode",
                    COALESCE("SubmittedAt", "CheckedAt", NOW())
                FROM "HomeworkSubmissions"
                WHERE "AnswerText" IS NOT NULL OR "AnswerCode" IS NOT NULL;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "HomeworkSubmissionVersions");
        }
    }
}
