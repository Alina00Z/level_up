using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace backend.Migrations
{
    /// <inheritdoc />
    public partial class NormalizeAchievementConditionTypes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                UPDATE "Achievements"
                SET "ConditionType" = CASE
                    WHEN "ConditionType" = 0 THEN 2
                    WHEN "ConditionType" = 3 THEN 5
                    WHEN "ConditionType" = 4 THEN 0
                    ELSE "ConditionType"
                END
                WHERE "ConditionType" IN (0, 3, 4);
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                UPDATE "Achievements"
                SET "ConditionType" = CASE
                    WHEN "ConditionType" = 2 AND "RequiredValue" = 1 THEN 0
                    WHEN "ConditionType" = 5 THEN 3
                    WHEN "ConditionType" = 0 THEN 4
                    ELSE "ConditionType"
                END
                WHERE "ConditionType" IN (0, 2, 5);
                """);
        }
    }
}
