using System.ComponentModel.DataAnnotations;

namespace Student_Distribution_Environment.Models;

public class Notification
{
    public long Id { get; set; }
    [Required]
    public string RecipientId { get; set; } = "";
    public int ClassId { get; set; }
    public int? PostId { get; set; }
    public Guid? ThreadId { get; set; }
    [Required]
    public string Summary { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public DateTime? ReadAt { get; set; }
    public DateOnly? ReminderSlot { get; set; }

    public static Notification ForPost(string recipient, int classId, int postId, string summary, DateTime now) =>
        new() { RecipientId = recipient, ClassId = classId, PostId = postId, Summary = summary, CreatedAt = now };

    public static Notification ForThread(string recipient, int classId, Guid threadId, string summary, DateTime now) =>
        new() { RecipientId = recipient, ClassId = classId, ThreadId = threadId, Summary = summary, CreatedAt = now };
}
