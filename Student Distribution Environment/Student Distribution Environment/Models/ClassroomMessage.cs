using System.ComponentModel.DataAnnotations;

namespace Student_Distribution_Environment.Models;

public class MessageThread
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public int ClassId { get; set; }
    [Required]
    public string SenderId { get; set; } = "";
    [Required]
    public string RepresentativeId { get; set; } = "";
    public bool IsAnonymous { get; init; }
    public DateTime LastMessageAt { get; set; }
}

public class ClassroomMessage
{
    public long Id { get; set; }
    public Guid ThreadId { get; set; }
    public bool FromRepresentative { get; set; }
    [Required, DataType(DataType.MultilineText)]
    public string Body { get; set; } = "";
    public DateTime SentAt { get; set; }
}
