using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace backend.Migrations
{
    /// <inheritdoc />
    public partial class Rating : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "GroupId",
                table: "StudentPointTransactions",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_StudentPointTransactions_GroupId",
                table: "StudentPointTransactions",
                column: "GroupId");

            migrationBuilder.AddForeignKey(
                name: "FK_StudentPointTransactions_Groups_GroupId",
                table: "StudentPointTransactions",
                column: "GroupId",
                principalTable: "Groups",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_StudentPointTransactions_Groups_GroupId",
                table: "StudentPointTransactions");

            migrationBuilder.DropIndex(
                name: "IX_StudentPointTransactions_GroupId",
                table: "StudentPointTransactions");

            migrationBuilder.DropColumn(
                name: "GroupId",
                table: "StudentPointTransactions");
        }
    }
}
