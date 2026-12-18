namespace Student_Distribution_Environment.Models;

// No rows for a membership means all subjects, including those added later.
public class SubjectEnrollment
{
    public required string UserID { get; init; }
    public int ClassID { get; init; }
    public int SubjectID { get; init; }
}
