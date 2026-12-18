using Student_Distribution_Environment.Models;

namespace Student_Distribution_Environment.Services;

public static class TaskFilter
{
    public static bool Matches(ClassTask task, DateTime now, string zone, string filter)
    {
        var today = ClassroomTime.Local(now, zone).Date;
        var due = ClassroomTime.Local(task.DueAt, zone).Date;
        var monday = today.AddDays(-((int)today.DayOfWeek + 6) % 7);

        return filter switch
        {
            "Today" => due == today,
            "This week" => due >= monday && due < monday.AddDays(7),
            "Upcoming" => task.DueAt > now,
            "Overdue" => task.DueAt <= now,
            _ => true
        };
    }
}
