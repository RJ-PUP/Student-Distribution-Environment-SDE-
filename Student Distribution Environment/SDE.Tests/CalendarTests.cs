using Student_Distribution_Environment.Models;
using Student_Distribution_Environment.Services;

namespace SDE.Tests;

public class CalendarTests
{
    private static readonly DateOnly Monday = new(2026, 12, 21);
    private static readonly DateTime Now = new(2026, 12, 21, 10, 0, 0);
    private static readonly List<Meeting> Regular = [new() { Day = DayOfWeek.Monday },
        new() { Day = DayOfWeek.Wednesday }, new() { Day = DayOfWeek.Friday }];

    [TestCase(-7, false)]
    [TestCase(0, true)]
    [TestCase(8, false)]
    [TestCase(21, true)]
    [TestCase(28, false)]
    public void OnlyFourMondaysAreEditable(int days, bool expected) =>
        Assert.That(ClassCalendar.IncludesWeek(Monday, Monday.AddDays(days)), Is.EqualTo(expected));

    [TestCase(0, 9, false)]
    [TestCase(0, 11, false)]
    [TestCase(2, 12, true)]
    [TestCase(3, 13, true)]
    [TestCase(4, 14, false)]
    [TestCase(6, 15, true)]
    [TestCase(7, 16, false)]
    public void MoveWednesdayWithinTheWeek(int offset, int hour, bool valid)
    {
        var form = new ClassMeetingForm { Date = Monday.AddDays(offset), Start = new(8, 0), End = new(hour, 0) };
        Assert.That(form.Check(Monday, Monday.AddDays(2), Regular, Now) == null, Is.EqualTo(valid));
    }

    [Test]
    public void OneSkippedMeetingKeepsOtherDaysAndTheNextWeek()
    {
        WeeklySchedule[] plans = [new() { Meetings = Regular },
            new() { WeekOf = Monday, Meetings = [Regular[0], Regular[2]] }];
        Assert.That(ScheduleService.ForWeek(plans, Monday).Select(m => m.Day),
            Is.EqualTo(new[] { DayOfWeek.Monday, DayOfWeek.Friday }));
        Assert.That(ScheduleService.ForWeek(plans, Monday.AddDays(7)), Has.Count.EqualTo(3));
        Assert.That(ClassCalendar.DateOf(Monday.AddDays(7), DayOfWeek.Sunday), Is.EqualTo(new DateOnly(2027, 1, 3)));
    }
}
