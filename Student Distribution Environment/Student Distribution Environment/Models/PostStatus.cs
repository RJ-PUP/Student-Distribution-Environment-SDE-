using System.ComponentModel.DataAnnotations;

namespace Student_Distribution_Environment.Models;

public class PostStatus
{
    [Required]
    public string UserId { get; set; } = "";
    public int PostID { get; set; }
    public bool IsArchived { get; private set; }
    public DateTime? ArchivedAt { get; private set; }

    public DateTime? RestoredForEnd { get; private set; }

    public void SetArchived(bool archive, DateTime now, DateTime? expiredAt = null)
    {
        RestoredForEnd = archive ? null : expiredAt;
        if (IsArchived == archive)
            return;

        IsArchived = archive;
        ArchivedAt = archive ? now : null;
    }
}
