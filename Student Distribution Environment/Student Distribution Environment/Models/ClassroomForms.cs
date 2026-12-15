using System.ComponentModel.DataAnnotations;

namespace Student_Distribution_Environment.Models;

public class CreateClassroomForm
{
    [Required, StringLength(120), Display(Name = "Classroom name")]
    public string Name { get; set; } = "";

    [StringLength(1000), Display(Name = "Description (optional)")]
    public string? Description { get; set; }

    [Required, StringLength(80), Display(Name = "Classroom timezone")]
    public string TimeZoneId { get; set; } = Services.ClassroomTime.DefaultZone;
}

public class JoinClassroomForm
{
    [Required, StringLength(64), Display(Name = "Join code")]
    public string Code { get; set; } = "";
}

public record ClassroomRow(int Id, string Name, string? Description, string Role);
public record ClassroomPage(Classroom Classroom, string Role);
public record MemberRow(string UserId, string Name, string Role);
public record MembersPage(Classroom Classroom, string Role, IReadOnlyList<MemberRow> Roster);
