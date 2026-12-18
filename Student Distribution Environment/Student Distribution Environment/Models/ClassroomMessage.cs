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

public class StartMessageForm
{
    [Required, Display(Name = "Representative")]
    public string Recipient { get; set; } = "";

    [Required, Display(Name = "Show your name")]
    public bool? Anonymous { get; set; }

    [Required, StringLength(4000), Display(Name = "Question")]
    public string Body { get; set; } = "";
}

public class ReplyForm
{
    [Required, StringLength(4000), Display(Name = "Reply")]
    public string Body { get; set; } = "";
}

public record RepresentativeOption(string Id, string Name, string Role);
public record ThreadSummary(Guid Id, string Classroom, string OtherParticipant, DateTime LastMessageAt);
public record MessageRow(string Author, string Body, DateTime SentAt, bool IsOwnMessage);
public record ThreadDetails(Guid Id, string Classroom, string OtherParticipant, bool Anonymous,
    bool ViewerIsSender, IReadOnlyList<MessageRow> Messages);
