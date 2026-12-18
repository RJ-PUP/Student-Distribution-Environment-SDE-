using System.ComponentModel.DataAnnotations;

namespace Student_Distribution_Environment.Models;

public class SubjectForm : ScheduleForm
{
    [Required, StringLength(120), Display(Name = "Subject name")]
    public string Name { get; set; } = "";

    [Required, StringLength(32), Display(Name = "Subject code")]
    public string Code { get; set; } = "";

    [StringLength(1000), Display(Name = "Description (optional)")]
    public string? Description { get; set; }
}

public class PostForm
{
    [Microsoft.AspNetCore.Mvc.ModelBinding.BindRequired, EnumDataType(typeof(PostKind)), Display(Name = "Post kind")]
    public PostKind Kind { get; set; }

    [Required, StringLength(160)]
    public string Title { get; set; } = "";

    [Required, StringLength(8000)]
    public string Content { get; set; } = "";

    [Display(Name = "Until (optional)")]
    public DateTime? Until { get; set; }

    [Display(Name = "Deadline")]
    public DateTime? Due { get; set; }

    [Display(Name = "Starts at")]
    public DateTime? Starts { get; set; }

    [Display(Name = "Ends at (optional)")]
    public DateTime? Ends { get; set; }

    [StringLength(160)]
    public string? Location { get; set; }
}

public class FeedItem
{
    public required Post Post { get; init; }
    public required Subject Subject { get; init; }
    public required Classroom Classroom { get; init; }
    public DateTime? ArchivedAt { get; init; }
}
public record FeedList(IReadOnlyList<FeedItem> Items, bool Archived = false, bool ShowClassroom = true);
public record DashboardPage(string? Name, IReadOnlyList<ClassroomRow> Classes,
    IReadOnlyList<FeedItem> Tasks, IReadOnlyList<FeedItem> Updates);
public record ClassroomPage(Classroom Classroom, string Role, string UserId, IReadOnlyList<Subject> Subjects,
    IReadOnlyList<FeedItem> Feed, Subject? SelectedSubject);
public record PostDetails(FeedItem Item, string Author, bool CanManage);
