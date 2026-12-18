using Student_Distribution_Environment.Models;
using Student_Distribution_Environment.Services;

namespace SDE.Tests;

public class TaskTests
{
    [TestCase("Today", -1, false)]
    [TestCase("Today", 1, true)]
    [TestCase("This week", -1, false)]
    [TestCase("This week", 167, true)]
    [TestCase("This week", 168, false)]
    [TestCase("Overdue", 0, true)]
    [TestCase("Upcoming", 0, false)]
    [TestCase("Upcoming", 1, true)]
    public void FilterUsesMondayMidnightInManila(string filter, int hours, bool expected)
    {
        var now = new DateTime(2026, 12, 20, 16, 0, 0, DateTimeKind.Utc);
        var task = new ClassTask { DueAt = now.AddHours(hours) };

        var visible = TaskFilter.Matches(task, now, "Asia/Manila", filter);

        Assert.That(visible, Is.EqualTo(expected));
    }

    [Test]
    public void RepeatedArchivePreservesTheOriginalTime()
    {
        var state = new PostStatus();
        var first = DateTime.UtcNow;

        state.SetArchived(true, first);
        state.SetArchived(true, first.AddMinutes(2));

        Assert.That(state.ArchivedAt, Is.EqualTo(first));
    }

    [Test]
    public void RestoreClearsTheArchiveTime()
    {
        var state = new PostStatus();
        var now = DateTime.UtcNow;
        state.SetArchived(true, now);

        state.SetArchived(false, now.AddHours(1));

        Assert.That(state.IsArchived, Is.False);
        Assert.That(state.ArchivedAt, Is.Null);
    }
}
