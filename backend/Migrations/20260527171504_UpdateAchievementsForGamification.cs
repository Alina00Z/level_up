using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace backend.Migrations
{
    /// <inheritdoc />
    public partial class UpdateAchievementsForGamification : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_StudentAchievements_StudentId_AchievementId",
                table: "StudentAchievements");

            migrationBuilder.AddColumn<string>(
                name: "Comment",
                table: "StudentAchievements",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "CourseId",
                table: "StudentAchievements",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "CourseId",
                table: "Achievements",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "UpdatedAt",
                table: "Achievements",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.UpdateData(
                table: "Achievements",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "ConditionType", "CourseId", "UpdatedAt" },
                values: new object[] { 2, null, null });

            migrationBuilder.UpdateData(
                table: "Achievements",
                keyColumn: "Id",
                keyValue: 2,
                columns: new[] { "CourseId", "UpdatedAt" },
                values: new object[] { null, null });

            migrationBuilder.UpdateData(
                table: "Achievements",
                keyColumn: "Id",
                keyValue: 3,
                columns: new[] { "CourseId", "UpdatedAt" },
                values: new object[] { null, null });

            migrationBuilder.UpdateData(
                table: "Achievements",
                keyColumn: "Id",
                keyValue: 4,
                columns: new[] { "ConditionType", "CourseId", "UpdatedAt" },
                values: new object[] { 5, null, null });

            migrationBuilder.CreateIndex(
                name: "IX_StudentAchievements_CourseId",
                table: "StudentAchievements",
                column: "CourseId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentAchievements_StudentId_AchievementId",
                table: "StudentAchievements",
                columns: new[] { "StudentId", "AchievementId" },
                unique: true,
                filter: "\"CourseId\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_StudentAchievements_StudentId_AchievementId_CourseId",
                table: "StudentAchievements",
                columns: new[] { "StudentId", "AchievementId", "CourseId" },
                unique: true,
                filter: "\"CourseId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Achievements_CourseId",
                table: "Achievements",
                column: "CourseId");

            migrationBuilder.AddForeignKey(
                name: "FK_Achievements_Courses_CourseId",
                table: "Achievements",
                column: "CourseId",
                principalTable: "Courses",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_StudentAchievements_Courses_CourseId",
                table: "StudentAchievements",
                column: "CourseId",
                principalTable: "Courses",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Achievements_Courses_CourseId",
                table: "Achievements");

            migrationBuilder.DropForeignKey(
                name: "FK_StudentAchievements_Courses_CourseId",
                table: "StudentAchievements");

            migrationBuilder.DropIndex(
                name: "IX_StudentAchievements_CourseId",
                table: "StudentAchievements");

            migrationBuilder.DropIndex(
                name: "IX_StudentAchievements_StudentId_AchievementId",
                table: "StudentAchievements");

            migrationBuilder.DropIndex(
                name: "IX_StudentAchievements_StudentId_AchievementId_CourseId",
                table: "StudentAchievements");

            migrationBuilder.DropIndex(
                name: "IX_Achievements_CourseId",
                table: "Achievements");

            migrationBuilder.DropColumn(
                name: "Comment",
                table: "StudentAchievements");

            migrationBuilder.DropColumn(
                name: "CourseId",
                table: "StudentAchievements");

            migrationBuilder.DropColumn(
                name: "CourseId",
                table: "Achievements");

            migrationBuilder.DropColumn(
                name: "UpdatedAt",
                table: "Achievements");

            migrationBuilder.UpdateData(
                table: "Achievements",
                keyColumn: "Id",
                keyValue: 1,
                column: "ConditionType",
                value: 0);

            migrationBuilder.UpdateData(
                table: "Achievements",
                keyColumn: "Id",
                keyValue: 4,
                column: "ConditionType",
                value: 3);

            migrationBuilder.CreateIndex(
                name: "IX_StudentAchievements_StudentId_AchievementId",
                table: "StudentAchievements",
                columns: new[] { "StudentId", "AchievementId" },
                unique: true);
        }
    }
}
