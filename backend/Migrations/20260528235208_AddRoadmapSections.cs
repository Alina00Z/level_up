using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace backend.Migrations
{
    /// <inheritdoc />
    public partial class AddRoadmapSections : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "RoadmapSectionId",
                table: "CourseTopics",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "RoadmapSections",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    CourseId = table.Column<int>(type: "integer", nullable: false),
                    Title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    Icon = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                    OrderIndex = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RoadmapSections", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RoadmapSections_Courses_CourseId",
                        column: x => x.CourseId,
                        principalTable: "Courses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CourseTopics_RoadmapSectionId",
                table: "CourseTopics",
                column: "RoadmapSectionId");

            migrationBuilder.CreateIndex(
                name: "IX_RoadmapSections_CourseId_OrderIndex",
                table: "RoadmapSections",
                columns: new[] { "CourseId", "OrderIndex" });

            migrationBuilder.AddForeignKey(
                name: "FK_CourseTopics_RoadmapSections_RoadmapSectionId",
                table: "CourseTopics",
                column: "RoadmapSectionId",
                principalTable: "RoadmapSections",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CourseTopics_RoadmapSections_RoadmapSectionId",
                table: "CourseTopics");

            migrationBuilder.DropTable(
                name: "RoadmapSections");

            migrationBuilder.DropIndex(
                name: "IX_CourseTopics_RoadmapSectionId",
                table: "CourseTopics");

            migrationBuilder.DropColumn(
                name: "RoadmapSectionId",
                table: "CourseTopics");
        }
    }
}
