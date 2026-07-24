using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace backend.Migrations
{
    /// <inheritdoc />
    public partial class UpdateChatRoomFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ChatRooms_GroupHomeworkAssignments_GroupHomeworkAssignmentId",
                table: "ChatRooms");

            migrationBuilder.DropIndex(
                name: "IX_ChatRooms_GroupHomeworkAssignmentId",
                table: "ChatRooms");

            migrationBuilder.RenameColumn(
                name: "GroupHomeworkAssignmentId",
                table: "ChatRooms",
                newName: "HomeworkAssignmentId");

            migrationBuilder.AddColumn<int>(
                name: "GroupId",
                table: "ChatRooms",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_ChatRooms_GroupId",
                table: "ChatRooms",
                column: "GroupId");

            migrationBuilder.CreateIndex(
                name: "IX_ChatRooms_HomeworkAssignmentId",
                table: "ChatRooms",
                column: "HomeworkAssignmentId");

            migrationBuilder.AddForeignKey(
                name: "FK_ChatRooms_Groups_GroupId",
                table: "ChatRooms",
                column: "GroupId",
                principalTable: "Groups",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_ChatRooms_HomeworkAssignments_HomeworkAssignmentId",
                table: "ChatRooms",
                column: "HomeworkAssignmentId",
                principalTable: "HomeworkAssignments",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ChatRooms_Groups_GroupId",
                table: "ChatRooms");

            migrationBuilder.DropForeignKey(
                name: "FK_ChatRooms_HomeworkAssignments_HomeworkAssignmentId",
                table: "ChatRooms");

            migrationBuilder.DropIndex(
                name: "IX_ChatRooms_GroupId",
                table: "ChatRooms");

            migrationBuilder.DropIndex(
                name: "IX_ChatRooms_HomeworkAssignmentId",
                table: "ChatRooms");

            migrationBuilder.DropColumn(
                name: "GroupId",
                table: "ChatRooms");

            migrationBuilder.RenameColumn(
                name: "HomeworkAssignmentId",
                table: "ChatRooms",
                newName: "GroupHomeworkAssignmentId");

            migrationBuilder.CreateIndex(
                name: "IX_ChatRooms_GroupHomeworkAssignmentId",
                table: "ChatRooms",
                column: "GroupHomeworkAssignmentId",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_ChatRooms_GroupHomeworkAssignments_GroupHomeworkAssignmentId",
                table: "ChatRooms",
                column: "GroupHomeworkAssignmentId",
                principalTable: "GroupHomeworkAssignments",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
