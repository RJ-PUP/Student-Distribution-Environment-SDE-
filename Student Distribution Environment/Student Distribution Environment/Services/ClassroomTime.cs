namespace Student_Distribution_Environment.Services;

public static class ClassroomTime
{
    public const string DefaultZone = "Asia/Manila";

    public static bool TryZone(string id, out TimeZoneInfo? zone) =>
        TimeZoneInfo.TryFindSystemTimeZoneById(id, out zone);

    public static DateTime Local(DateTime utc, string zone) =>
        TimeZoneInfo.ConvertTimeFromUtc(utc, TimeZoneInfo.FindSystemTimeZoneById(zone));

    public static DateTime? Utc(DateTime? input, string zoneId)
    {
        if (input is null)
            return null;

        var local = DateTime.SpecifyKind(input.Value, DateTimeKind.Unspecified);
        var zone = TimeZoneInfo.FindSystemTimeZoneById(zoneId);
        return zone.IsInvalidTime(local) || zone.IsAmbiguousTime(local)
            ? null : TimeZoneInfo.ConvertTimeToUtc(local, zone);
    }

    public static string Display(DateTime utc, string zone) => $"{Local(utc, zone):MMM d, yyyy h:mm tt} ({zone})";

    public static string? ReminderKind(DateTime due, DateTime now, string zone)
    {
        if (now >= due)
            return "Overdue";

        return Local(now, zone).Date == Local(due, zone).Date ? "Due today" : null;
    }
}
