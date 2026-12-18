using System.ComponentModel.DataAnnotations;

namespace Student_Distribution_Environment.Models;

public class WeeklySchedule
{
    public int Id { get; set; }
    public int SubjectID { get; set; }

    // A null week is the regular timetable. An empty override skips one week.
    public DateOnly? WeekOf { get; set; }
    public List<Meeting> Meetings { get; set; } = [];
}

public class Meeting
{
    public int Id { get; set; }
    public DayOfWeek Day { get; set; }
    public TimeOnly Start { get; set; }
    public TimeOnly End { get; set; }
    [StringLength(100)]
    public string? Room { get; set; }
}

public class MeetingForm
{
    public bool Selected { get; set; }
    public TimeOnly? Start { get; set; }
    public TimeOnly? End { get; set; }
    [StringLength(100)]
    public string? Room { get; set; }
}

public class ScheduleForm : IValidatableObject
{
    public MeetingForm[] Days { get; set; } = Enumerable.Range(0, 7).Select(_ => new MeetingForm()).ToArray();
    public static DayOfWeek Day(int i) => (DayOfWeek)((i + 1) % 7);

    public void Load(WeeklySchedule? schedule)
    {
        if (schedule is null) return;
        foreach (var slot in schedule.Meetings)
            Days[((int)slot.Day + 6) % 7] = new MeetingForm
            {
                Selected = true, Start = slot.Start, End = slot.End, Room = slot.Room
            };
    }

    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (Days.Length != 7 || Days.Any(d => d is null))
        {
            yield return new ValidationResult("Select days from Monday through Sunday.");
            yield break;
        }
        for (var i = 0; i < Days.Length; i++)
        {
            var slot = Days[i];
            if (!slot.Selected) continue;
            if (slot.Start is null || slot.End is null || slot.End <= slot.Start)
                yield return new ValidationResult($"For {Day(i)}, enter a start time and a later end time.",
                    [$"Days[{i}].End"]);
        }
    }

    public List<Meeting> SelectedMeetings() => Days.Select((slot, i) => new { slot, day = Day(i) })
        .Where(row => row.slot.Selected).Select(row => new Meeting
        {
            Day = row.day, Start = row.slot.Start!.Value, End = row.slot.End!.Value,
            Room = row.slot.Room?.Trim()
        }).ToList();
}
