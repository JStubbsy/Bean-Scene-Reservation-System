using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BeanScene.Data.Migrations
{
    /// <inheritdoc />
    public partial class ChangeMemberToPlural : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Member_AspNetUsers_AspNetUserId",
                table: "Member");

            migrationBuilder.DropForeignKey(
                name: "FK_Reservations_Member_MemberNo",
                table: "Reservations");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Member",
                table: "Member");

            migrationBuilder.RenameTable(
                name: "Member",
                newName: "Members");

            migrationBuilder.RenameIndex(
                name: "IX_Member_AspNetUserId",
                table: "Members",
                newName: "IX_Members_AspNetUserId");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Members",
                table: "Members",
                column: "MemberNo");

            migrationBuilder.AddForeignKey(
                name: "FK_Members_AspNetUsers_AspNetUserId",
                table: "Members",
                column: "AspNetUserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Reservations_Members_MemberNo",
                table: "Reservations",
                column: "MemberNo",
                principalTable: "Members",
                principalColumn: "MemberNo",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Members_AspNetUsers_AspNetUserId",
                table: "Members");

            migrationBuilder.DropForeignKey(
                name: "FK_Reservations_Members_MemberNo",
                table: "Reservations");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Members",
                table: "Members");

            migrationBuilder.RenameTable(
                name: "Members",
                newName: "Member");

            migrationBuilder.RenameIndex(
                name: "IX_Members_AspNetUserId",
                table: "Member",
                newName: "IX_Member_AspNetUserId");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Member",
                table: "Member",
                column: "MemberNo");

            migrationBuilder.AddForeignKey(
                name: "FK_Member_AspNetUsers_AspNetUserId",
                table: "Member",
                column: "AspNetUserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Reservations_Member_MemberNo",
                table: "Reservations",
                column: "MemberNo",
                principalTable: "Member",
                principalColumn: "MemberNo",
                onDelete: ReferentialAction.SetNull);
        }
    }
}
