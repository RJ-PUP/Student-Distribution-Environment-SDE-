using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Student_Distribution_Environment.Data;
using Student_Distribution_Environment.Models;
using Student_Distribution_Environment.Services;

namespace Student_Distribution_Environment.Controllers;

[Authorize]
public class SubjectsController(ApplicationDbContext db, ClassroomAccess access, ScheduleService schedules, TimeProvider clock) : Controller
{
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpGet]
    public async Task<IActionResult> Create(int id)
    {
        if (!ClassroomRoles.IsRepresentative(await access.RoleAsync(id, UserId)))
            return NotFound();

        ViewData["ClassId"] = id;
        return View(new SubjectForm());
    }

    [HttpPost]
    public async Task<IActionResult> Create(int id, SubjectForm input)
    {
        await using var transaction = await access.LockAsync(id);
        if (!ClassroomRoles.IsRepresentative(await access.RoleAsync(id, UserId)))
            return NotFound();

        ViewData["ClassId"] = id;
        if (!ModelState.IsValid)
            return View(input);

        var subject = await schedules.CreateSubjectAsync(id, UserId, input);
        // A representative who chose specific subjects also follows one they create.
        if (await db.SubjectEnrollments.AnyAsync(e => e.UserID == UserId && e.ClassID == id))
        {
            db.SubjectEnrollments.Add(new SubjectEnrollment { UserID = UserId, ClassID = id, SubjectID = subject.SubjectID });
            await db.SaveChangesAsync();
        }
        await transaction.CommitAsync();
        TempData["Status"] = "Subject added.";
        return RedirectToAction("Details", "Classrooms", new { id, subjectId = subject.SubjectID });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var subject = await db.Subjects.FindAsync(id);
        if (subject == null || !await CanEditAsync(subject)) return NotFound();

        var input = new SubjectForm
        {
            Name = subject.SubjectName, Code = subject.SubjectCode, Description = subject.SubjectDescription
        };
        input.Load(await db.Schedules.Include(s => s.Meetings)
            .SingleOrDefaultAsync(s => s.SubjectID == id && s.WeekOf == null));
        return EditView(subject, input);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, SubjectForm input)
    {
        var subject = await db.Subjects.FindAsync(id);
        if (subject == null) return NotFound();
        await using var transaction = await access.LockAsync(subject.ClassID);
        if (!await CanEditAsync(subject)) return NotFound();
        if (!ModelState.IsValid) return EditView(subject, input);

        subject.SubjectName = input.Name.Trim();
        subject.SubjectCode = input.Code.Trim();
        subject.SubjectDescription = input.Description?.Trim();
        await schedules.SaveAsync(subject, null, input.SelectedMeetings());
        await transaction.CommitAsync();
        TempData["Status"] = "Subject updated.";
        return BackToSubject(subject);
    }

    private IActionResult EditView(Subject subject, SubjectForm input)
    {
        ViewData["SubjectId"] = subject.SubjectID;
        ViewData["ClassId"] = subject.ClassID;
        return View("Create", input);
    }

    private async Task<bool> CanEditAsync(Subject subject) =>
        ClassroomRoles.CanManageSubject(await access.RoleAsync(subject.ClassID, UserId), UserId, subject.CreatorId)
        && await access.SubjectsFor(UserId).AnyAsync(s => s.SubjectID == subject.SubjectID);

    private IActionResult BackToSubject(Subject subject) =>
        RedirectToAction("Details", "Classrooms", new { id = subject.ClassID, subjectId = subject.SubjectID });

    [HttpGet]
    public async Task<IActionResult> Week(int id, DateOnly week)
    {
        var subject = await db.Subjects.FindAsync(id);
        if (subject == null || !await CanChangeWeekAsync(subject, week)) return NotFound();

        var plans = await db.Schedules.Include(s => s.Meetings)
            .Where(s => s.SubjectID == id && (s.WeekOf == null || s.WeekOf == week)).ToListAsync();
        var input = new ScheduleForm();
        input.Load(plans.FirstOrDefault(s => s.WeekOf == week) ?? plans.FirstOrDefault(s => s.WeekOf == null));
        return WeekView(subject, week, input);
    }

    [HttpPost]
    public async Task<IActionResult> Week(int id, DateOnly week, ScheduleForm input, string mode)
    {
        var subject = await db.Subjects.FindAsync(id);
        if (subject == null) return NotFound();
        await using var transaction = await access.LockAsync(subject.ClassID);
        if (!await CanChangeWeekAsync(subject, week)) return NotFound();
        if (mode is not ("change" or "skip" or "reset")) return BadRequest();
        if (mode == "change")
        {
            if (!input.Days.Any(d => d?.Selected == true))
                ModelState.AddModelError("", "Choose a day or use Skip week.");
            if (!ModelState.IsValid) return WeekView(subject, week, input);
        }

        await schedules.SaveAsync(subject, week, mode switch
        {
            "reset" => null,
            "skip" => [],
            _ => input.SelectedMeetings()
        });
        await transaction.CommitAsync();
        TempData["Status"] = $"Schedule updated for {week:MMM d} to {week.AddDays(6):MMM d}.";
        return BackToSubject(subject);
    }

    [HttpGet]
    public async Task<IActionResult> Meeting(int id, DateOnly week, DateOnly? original)
    {
        var subject = await db.Subjects.FindAsync(id);
        if (subject == null || !await CanChangeWeekAsync(subject, week)) return NotFound();

        var slots = await MeetingsAsync(id, week);
        var now = await LocalTimeAsync(subject);
        var input = new ClassMeetingForm();
        if (original is DateOnly date)
        {
            var slot = slots.SingleOrDefault(m => ClassCalendar.DateOf(week, m.Day) == date);
            if (slot == null || date.ToDateTime(slot.End) <= now) return NotFound();
            input.Date = date;
            input.Start = slot.Start;
            input.End = slot.End;
            input.Room = slot.Room;
        }
        else
        {
            input.Date = Enumerable.Range(0, 7).Select(i => week.AddDays(i))
                .Where(day => day >= DateOnly.FromDateTime(now) && !slots.Any(m => m.Day == day.DayOfWeek))
                .Cast<DateOnly?>().FirstOrDefault();
        }
        return MeetingView(subject, week, original, input);
    }

    [HttpPost]
    public async Task<IActionResult> Meeting(int id, DateOnly week, DateOnly? original, ClassMeetingForm input, string mode)
    {
        var subject = await db.Subjects.FindAsync(id);
        if (subject == null) return NotFound();
        await using var transaction = await access.LockAsync(subject.ClassID);
        if (!await CanChangeWeekAsync(subject, week)) return NotFound();
        if (mode != "save" && (mode != "remove" || original == null)) return BadRequest();

        var slots = await MeetingsAsync(id, week);
        var now = await LocalTimeAsync(subject);
        if (original is DateOnly date)
        {
            var slot = slots.SingleOrDefault(m => ClassCalendar.DateOf(week, m.Day) == date);
            if (slot == null || date.ToDateTime(slot.End) <= now) return NotFound();
            slots.Remove(slot);
        }
        if (mode == "save")
        {
            if (input.Check(week, original, slots, now) is string error)
                ModelState.AddModelError("", error);
            if (!ModelState.IsValid) return MeetingView(subject, week, original, input);
            slots.Add(new Meeting
            {
                Day = input.Date!.Value.DayOfWeek, Start = input.Start!.Value,
                End = input.End!.Value, Room = input.Room?.Trim()
            });
        }
        await schedules.SaveAsync(subject, week, slots);
        await transaction.CommitAsync();
        TempData["Status"] = mode == "remove" ? $"Class removed for {original:MMM d}." : $"Class saved for {input.Date:MMM d}.";
        return BackToSubject(subject);
    }

    private async Task<List<Meeting>> MeetingsAsync(int id, DateOnly week)
    {
        var plans = await db.Schedules.AsNoTracking().Include(s => s.Meetings)
            .Where(s => s.SubjectID == id && (s.WeekOf == null || s.WeekOf == week)).ToListAsync();
        // Each override owns its own rows. Never move a tracked regular meeting into it.
        return ScheduleService.ForWeek(plans, week)
            .Select(m => new Meeting { Day = m.Day, Start = m.Start, End = m.End, Room = m.Room }).ToList();
    }

    private async Task<DateTime> LocalTimeAsync(Subject subject)
    {
        var classroom = (await db.Classrooms.FindAsync(subject.ClassID))!;
        return ClassroomTime.Local(clock.GetUtcNow().UtcDateTime, classroom.TimeZoneId);
    }

    private IActionResult MeetingView(Subject subject, DateOnly week, DateOnly? original, ClassMeetingForm input)
    {
        ViewData["Subject"] = subject;
        ViewData["Week"] = week;
        ViewData["Original"] = original;
        return View("Meeting", input);
    }

    private async Task<bool> CanChangeWeekAsync(Subject subject, DateOnly week)
    {
        if (!ClassroomRoles.IsRepresentative(await access.RoleAsync(subject.ClassID, UserId))
            || !await access.SubjectsFor(UserId).AnyAsync(s => s.SubjectID == subject.SubjectID)) return false;
        var classroom = (await db.Classrooms.FindAsync(subject.ClassID))!;
        var monday = ScheduleService.Monday(clock.GetUtcNow().UtcDateTime, classroom.TimeZoneId);
        return ClassCalendar.IncludesWeek(monday, week);
    }

    private IActionResult WeekView(Subject subject, DateOnly week, ScheduleForm input)
    {
        ViewData["Subject"] = subject;
        ViewData["Week"] = week;
        return View("Week", input);
    }
}
