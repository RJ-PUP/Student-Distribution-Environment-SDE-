using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Student_Distribution_Environment.Migrations
{
    /// <inheritdoc />
    public partial class ClassroomSchedulesAndArchives : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "RestoredForEnd",
                table: "PostStatuses",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "ScheduleWeek",
                table: "Posts",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "AutoArchive",
                table: "AspNetUsers",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.CreateTable(
                name: "Schedules",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SubjectID = table.Column<int>(type: "int", nullable: false),
                    WeekOf = table.Column<DateOnly>(type: "date", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Schedules", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Schedules_Subjects_SubjectID",
                        column: x => x.SubjectID,
                        principalTable: "Subjects",
                        principalColumn: "SubjectID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Meeting",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Day = table.Column<int>(type: "int", nullable: false),
                    Start = table.Column<TimeOnly>(type: "time", nullable: false),
                    End = table.Column<TimeOnly>(type: "time", nullable: false),
                    Room = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ScheduleId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Meeting", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Meeting_Schedules_ScheduleId",
                        column: x => x.ScheduleId,
                        principalTable: "Schedules",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Posts_SubjectID_ScheduleWeek_StartsAt",
                table: "Posts",
                columns: new[] { "SubjectID", "ScheduleWeek", "StartsAt" },
                unique: true,
                filter: "[ScheduleWeek] IS NOT NULL AND [RemovedAt] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Meeting_ScheduleId_Day",
                table: "Meeting",
                columns: new[] { "ScheduleId", "Day" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Schedules_SubjectID_WeekOf",
                table: "Schedules",
                columns: new[] { "SubjectID", "WeekOf" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Meeting");

            migrationBuilder.DropTable(
                name: "Schedules");

            migrationBuilder.DropIndex(
                name: "IX_Posts_SubjectID_ScheduleWeek_StartsAt",
                table: "Posts");

            migrationBuilder.DropColumn(
                name: "RestoredForEnd",
                table: "PostStatuses");

            migrationBuilder.DropColumn(
                name: "ScheduleWeek",
                table: "Posts");

            migrationBuilder.DropColumn(
                name: "AutoArchive",
                table: "AspNetUsers");
        }
    }
}
