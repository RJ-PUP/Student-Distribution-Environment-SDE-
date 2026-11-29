using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Student_Distribution_Environment.Migrations
{
    /// <inheritdoc />
    public partial class MakeClassroomJoinCodeUnique : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_Classrooms_JoinCode",
                table: "Classrooms",
                column: "JoinCode",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Classrooms_JoinCode",
                table: "Classrooms");
        }
    }
}
