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
        ClassroomRoles.CanManageSubject(await access.RoleAsync(subject.ClassID, UserId), UserId, subject.CreatorId);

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

    private async Task<bool> CanChangeWeekAsync(Subject subject, DateOnly week)
    {
        if (!ClassroomRoles.IsRepresentative(await access.RoleAsync(subject.ClassID, UserId))) return false;
        var classroom = (await db.Classrooms.FindAsync(subject.ClassID))!;
        var monday = ScheduleService.Monday(clock.GetUtcNow().UtcDateTime, classroom.TimeZoneId);
        return week == monday || week == monday.AddDays(7);
    }

    private IActionResult WeekView(Subject subject, DateOnly week, ScheduleForm input)
    {
        ViewData["Subject"] = subject;
        ViewData["Week"] = week;
        return View("Week", input);
    }
}
