using Student_Distribution_Environment.Models;

namespace SDE.Tests;

public class SubjectChoiceTests
{
    [Test]
    public void AllSubjectsRequiresNoIndividualChoices()
    {
        var choices = new SubjectChoices { AllSubjects = true };
        Assert.That(choices.Check([1, 2]), Is.Null);
    }

    [Test]
    public void SelectedSubjectsCanIncludeSeveralFromTheClass()
    {
        var choices = new SubjectChoices { AllSubjects = false, SubjectIds = [1, 3] };
        Assert.That(choices.Check([1, 2, 3]), Is.Null);
    }

    [Test]
    public void EmptySelectionCannotSilentlySwitchToAllSubjects()
    {
        var choices = new SubjectChoices { AllSubjects = false };
        Assert.That(choices.Check([1, 2]), Is.Not.Null);
    }

    [Test]
    public void SubjectFromAnotherClassRejectsTheWholeSelection()
    {
        var choices = new SubjectChoices { AllSubjects = false, SubjectIds = [1, 9] };
        Assert.That(choices.Check([1, 2]), Is.Not.Null);
    }
}
