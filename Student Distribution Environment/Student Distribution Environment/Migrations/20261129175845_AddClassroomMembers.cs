using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Student_Distribution_Environment.Migrations
{
    /// <inheritdoc />
    public partial class AddClassroomMembers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ClassroomMembers",
                columns: table => new
                {
                    UserID = table.Column<string>(type: "text", nullable: false),
                    ClassID = table.Column<int>(type: "integer", nullable: false),
                    UserRole = table.Column<string>(type: "text", nullable: false),
                    JoinedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClassroomMembers", x => new { x.UserID, x.ClassID });
                    table.ForeignKey(
                        name: "FK_ClassroomMembers_AspNetUsers_UserID",
                        column: x => x.UserID,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ClassroomMembers_Classrooms_ClassID",
                        column: x => x.ClassID,
                        principalTable: "Classrooms",
                        principalColumn: "ClassID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ClassroomMembers_ClassID",
                table: "ClassroomMembers",
                column: "ClassID");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ClassroomMembers");
        }
    }
}
