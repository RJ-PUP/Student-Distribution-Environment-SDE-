using System.ComponentModel.DataAnnotations;

namespace Student_Distribution_Environment.Models;

public abstract class Post
{
    [Key]
    public int PostID { get; set; }
    public int SubjectID { get; set; }
    [Required]
    public string AuthorId { get; set; } = "";
    [Required, Display(Name = "Title")]
    public string PostTitle { get; set; } = "";
    [Required, DataType(DataType.MultilineText), Display(Name = "Content")]
    public string PostDescription { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? RemovedAt { get; set; }
    public abstract PostKind Kind { get; }
}

public class Announcement : Post
{
    public DateTime? UntilAt { get; set; }
    public override PostKind Kind => PostKind.Announcement;
}

public class ClassTask : Post
{
    public DateTime DueAt { get; set; }
    public override PostKind Kind => PostKind.Task;
}

public class Event : Post
{
    public DateOnly? ScheduleWeek { get; set; }
    public DateTime StartsAt { get; set; }
    public DateTime? EndsAt { get; set; }
    [Required]
    public string Location { get; set; } = "";
    public override PostKind Kind => PostKind.Event;
}

public enum PostKind { Announcement, Task, Event }
