using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Student_Distribution_Environment.Migrations
{
    /// <inheritdoc />
    public partial class ClassOptions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Subjects_ClassID",
                table: "Subjects");

            migrationBuilder.AddUniqueConstraint(
                name: "AK_Subjects_ClassID_SubjectID",
                table: "Subjects",
                columns: new[] { "ClassID", "SubjectID" });

            migrationBuilder.CreateTable(
                name: "SubjectEnrollments",
                columns: table => new
                {
                    UserID = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ClassID = table.Column<int>(type: "int", nullable: false),
                    SubjectID = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SubjectEnrollments", x => new { x.UserID, x.ClassID, x.SubjectID });
                    table.ForeignKey(
                        name: "FK_SubjectEnrollments_ClassroomMembers_UserID_ClassID",
                        columns: x => new { x.UserID, x.ClassID },
                        principalTable: "ClassroomMembers",
                        principalColumns: new[] { "UserID", "ClassID" },
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_SubjectEnrollments_Subjects_ClassID_SubjectID",
                        columns: x => new { x.ClassID, x.SubjectID },
                        principalTable: "Subjects",
                        principalColumns: new[] { "ClassID", "SubjectID" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SubjectEnrollments_ClassID_SubjectID",
                table: "SubjectEnrollments",
                columns: new[] { "ClassID", "SubjectID" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SubjectEnrollments");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_Subjects_ClassID_SubjectID",
                table: "Subjects");

            migrationBuilder.CreateIndex(
                name: "IX_Subjects_ClassID",
                table: "Subjects",
                column: "ClassID");
        }
    }
}
