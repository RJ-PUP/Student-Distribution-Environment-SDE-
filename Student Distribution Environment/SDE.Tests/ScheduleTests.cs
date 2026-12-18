using Student_Distribution_Environment.Models;
using Student_Distribution_Environment.Services;

namespace SDE.Tests;

public class ScheduleTests
{
    private static readonly DateOnly Monday = new(2026, 12, 21);

    [TestCase(-1, 14)]
    [TestCase(0, 21)]
    [TestCase(167, 21)]
    [TestCase(168, 28)]
    public void WeekStartsAtLocalMidnight(int hours, int day)
    {
        var sundayUtc = new DateTime(2026, 12, 20, 16, 0, 0, DateTimeKind.Utc);
        Assert.That(ScheduleService.Monday(sundayUtc.AddHours(hours), "Asia/Manila").Day, Is.EqualTo(day));
    }

    [Test]
    public void SkipAndOverrideApplyOnlyToTheirOwnWeek()
    {
        WeeklySchedule[] plans =
        [
            new() { Meetings = [new Meeting { Day = DayOfWeek.Tuesday }] },
            new() { WeekOf = Monday, Meetings = [] },
            new() { WeekOf = Monday.AddDays(7), Meetings = [new Meeting { Day = DayOfWeek.Saturday }] }
        ];

        Assert.That(ScheduleService.ForWeek(plans, Monday), Is.Empty);
        Assert.That(ScheduleService.ForWeek(plans, Monday.AddDays(7)).Single().Day, Is.EqualTo(DayOfWeek.Saturday));
        Assert.That(ScheduleService.ForWeek(plans, Monday.AddDays(14)).Single().Day, Is.EqualTo(DayOfWeek.Tuesday));
    }

    [TestCase(null, false)]
    [TestCase(7, false)]
    [TestCase(8, false)]
    [TestCase(9, true)]
    public void CheckedDaysNeedALaterEnd(int? hour, bool valid)
    {
        var input = new ScheduleForm();
        input.Days[0] = new MeetingForm
        {
            Selected = true, Start = new TimeOnly(8, 0),
            End = hour.HasValue ? new TimeOnly(hour.Value, 0) : null
        };
        Assert.That(!input.Validate(new(input)).Any(), Is.EqualTo(valid));
    }

    [Test]
    public void WeeklyEditPreservesSundayAndOptionalRoom()
    {
        var input = new ScheduleForm();
        input.Load(new WeeklySchedule { Meetings = [new Meeting { Day = DayOfWeek.Sunday, Room = " 405 " }] });
        var saved = input.SelectedMeetings().Single();
        Assert.That(saved.Day, Is.EqualTo(DayOfWeek.Sunday));
        Assert.That(saved.Room, Is.EqualTo("405"));
    }

    [Test]
    public void RestoreOfExpiredPostIsTiedToThatDeadline()
    {
        var status = new PostStatus();
        var due = DateTime.UtcNow;
        status.SetArchived(false, due.AddHours(1), due);
        Assert.That(status.RestoredForEnd, Is.EqualTo(due));
        status.SetArchived(true, due.AddHours(2));
        Assert.That(status.RestoredForEnd, Is.Null);
        Assert.That(status.IsArchived, Is.True);
    }
}
