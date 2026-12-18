using System.ComponentModel.DataAnnotations;

namespace Student_Distribution_Environment.Models;

public record ClassCalendar(Subject Subject, DateOnly Monday, List<WeeklySchedule> Plans, bool CanEdit, DateTime LocalNow)
{
    public const int Weeks = 4;

    public static bool IncludesWeek(DateOnly monday, DateOnly week) =>
        week.DayOfWeek == DayOfWeek.Monday && week >= monday && week < monday.AddDays(Weeks * 7);

    public static DateOnly DateOf(DateOnly monday, DayOfWeek day) =>
        monday.AddDays(((int)day + 6) % 7);

    public static bool SameTimeAndRoom(Meeting a, Meeting b) =>
        a.Start == b.Start && a.End == b.End && a.Room == b.Room;
}

public class ClassMeetingForm
{
    [Required] public DateOnly? Date { get; set; }
    [Required] public TimeOnly? Start { get; set; }
    [Required] public TimeOnly? End { get; set; }
    [StringLength(100)] public string? Room { get; set; }

    public string? Check(DateOnly week, DateOnly? original, IReadOnlyList<Meeting> meetings, DateTime now)
    {
        if (Date is null || Start is null || End is null) return "Enter the date, start time and end time.";
        if (Date < week || Date > week.AddDays(6)) return "Choose a date in this week.";
        if (Start >= End) return "Choose an end time later than the start time.";
        if (Date.Value.ToDateTime(End.Value) <= now) return "Choose a class that has not ended.";
        if (original != Date && meetings.Any(m => m.Day == Date.Value.DayOfWeek))
            return "There is already a class on that day. Choose another date or edit the existing class.";
        return null;
    }
}
