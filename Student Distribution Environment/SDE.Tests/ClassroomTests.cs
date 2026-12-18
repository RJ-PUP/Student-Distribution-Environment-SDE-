using Student_Distribution_Environment.Services;

namespace SDE.Tests;

public class ClassroomRoleTests
{
    [TestCase("Owner", "Admin", true)]
    [TestCase("Admin", "Admin", false)]
    [TestCase("Admin", "Owner", false)]
    [TestCase("Admin", "Beadle", true)]
    [TestCase("Beadle", "Student", false)]
    [TestCase("Student", "Student", false)]
    public void MemberChangesRespectTheActorAndTarget(string actor, string target, bool expected)
    {
        var allowed = ClassroomRoles.CanManageMember(actor, target);

        Assert.That(allowed, Is.EqualTo(expected));
    }

    [TestCase("a", true)]
    [TestCase("b", false)]
    public void BeadleCanOnlyManageSubjectsTheyCreated(string creator, bool expected)
    {
        const string user = "a";

        var allowed = ClassroomRoles.CanManageSubject(ClassroomRoles.Beadle, user, creator);

        Assert.That(allowed, Is.EqualTo(expected));
    }
}

public class ClassroomTimeTests
{
    [TestCase(-31, null)]  // 11:59 pm in Manila on the previous day
    [TestCase(-30, "Due today")]
    [TestCase(-1, "Due today")]
    [TestCase(0, "Overdue")]
    [TestCase(1, "Overdue")]
    public void StatusUsesTheClassroomDayAndExactDeadline(int minutes, string? expected)
    {
        var due = new DateTime(2026, 12, 18, 16, 30, 0, DateTimeKind.Utc);
        var now = due.AddMinutes(minutes);

        var kind = ClassroomTime.DeadlineStatus(due, now, "Asia/Manila");

        Assert.That(kind, Is.EqualTo(expected));
    }

    [Test]
    public void LocalDeadlineSurvivesConversionToUtcAndBack()
    {
        var local = new DateTime(2026, 12, 19, 0, 30, 0);
        const string zone = "Asia/Manila";

        var utc = ClassroomTime.Utc(local, zone);

        Assert.That(utc, Is.EqualTo(new DateTime(2026, 12, 18, 16, 30, 0, DateTimeKind.Utc)));
        Assert.That(ClassroomTime.Local(utc!.Value, zone), Is.EqualTo(local));
    }
}
