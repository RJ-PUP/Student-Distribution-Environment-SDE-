using System.ComponentModel.DataAnnotations;

namespace Student_Distribution_Environment.Models;

public class CreateClassroomForm
{
    [Required, StringLength(120), Display(Name = "Classroom name")]
    public string Name { get; set; } = "";

    [StringLength(1000), Display(Name = "Description (optional)")]
    public string? Description { get; set; }

    public bool AddSubject { get; set; }
    public SubjectForm? FirstSubject { get; set; }
}

public class JoinClassroomForm
{
    [Required, StringLength(64), Display(Name = "Join code")]
    public string Code { get; set; } = "";
}

public class SubjectChoices
{
    [Required]
    public bool? AllSubjects { get; set; }
    public int[] SubjectIds { get; set; } = [];

    public string? Check(IReadOnlyCollection<int> available)
    {
        if (AllSubjects == true) return null;
        if (AllSubjects != false || SubjectIds.Length == 0)
            return "Select at least one subject or choose All subjects.";
        return SubjectIds.Except(available).Any() ? "Choose subjects from this classroom only." : null;
    }
}

public record ClassOptionsPage(Classroom Classroom, string Role, IReadOnlyList<Subject> Subjects, SubjectChoices Choices);
public record ClassroomRow(int Id, string Name, string? Description, string Role);
public record MemberRow(string UserId, string Name, string Role);
public record MembersPage(Classroom Classroom, string Role, IReadOnlyList<MemberRow> Roster);
