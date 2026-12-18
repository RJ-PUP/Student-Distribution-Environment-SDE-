using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Student_Distribution_Environment.Data;
using Student_Distribution_Environment.Models;
using Student_Distribution_Environment.Services;

namespace Student_Distribution_Environment.Controllers;

[Authorize]
[ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
public class ClassroomsController(ApplicationDbContext db, ClassroomAccess access, ClassroomFeed feed, ScheduleService schedules, TimeProvider clock) : Controller
{
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    public async Task<IActionResult> Index(string? q)
    {
        var subjects = await access.SubjectsFor(UserId).AsNoTracking()
            .OrderBy(s => s.SubjectName).ThenBy(s => s.SubjectID).ToListAsync();
        ViewData["Subjects"] = subjects.ToLookup(s => s.ClassID);
        var classes = await access.ClassesFor(UserId).ToListAsync();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim();
            bool Match(string? value) => value?.Contains(term, StringComparison.OrdinalIgnoreCase) == true;
            var matches = subjects.Where(s => Match(s.SubjectName) || Match(s.SubjectCode))
                .Select(s => s.ClassID).ToHashSet();
            classes = classes.Where(c => Match(c.Name) || Match(c.Description) || matches.Contains(c.Id)).ToList();
        }
        return View(classes);
    }

    [HttpGet]
    public IActionResult Create() => View(new CreateClassroomForm());

    [HttpPost]
    public async Task<IActionResult> Create(CreateClassroomForm input)
    {
        // Browsers submit the optional subject fields even when the checkbox is off.
        if (!input.AddSubject)
        {
            input.FirstSubject = null;
            foreach (var field in ModelState.FindKeysWithPrefix(nameof(input.FirstSubject)).ToArray())
                ModelState.Remove(field.Key);
        }
        else if (input.FirstSubject is null)
        {
            ModelState.AddModelError(nameof(input.FirstSubject), "Enter a subject name and code.");
        }

        if (!ModelState.IsValid)
            return View(input);

        const int attempts = 5;
        for (var attempt = 0; attempt < attempts; attempt++)
        {
            await using var transaction = await db.Database.BeginTransactionAsync();
            var classroom = new Classroom(input.Name.Trim(), input.Description?.Trim());
            db.Classrooms.Add(classroom);
            try
            {
                await db.SaveChangesAsync();
                db.ClassroomMembers.Add(new ClassroomMember(UserId, classroom.ClassID, ClassroomRoles.Owner));
                if (input.FirstSubject != null)
                    await schedules.CreateSubjectAsync(classroom.ClassID, UserId, input.FirstSubject);
                await db.SaveChangesAsync();
                await transaction.CommitAsync();
                TempData["Status"] = "Classroom created.";
                return RedirectToAction(nameof(Details), new { id = classroom.ClassID });
            }
            catch (DbUpdateException error) when (ClassroomAccess.ViolatesUniqueIndex(error, "IX_Classrooms_JoinCode"))
            {
                await transaction.RollbackAsync();
                db.ChangeTracker.Clear();
            }
        }

        ModelState.AddModelError("", "A join code could not be assigned. Try creating the classroom again.");
        return View(input);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        if (!ClassroomRoles.CanManageMembers(await access.RoleAsync(id, UserId))) return NotFound();
        var classroom = await db.Classrooms.SingleAsync(c => c.ClassID == id);
        ViewData["ClassId"] = id;
        return View("Create", new CreateClassroomForm { Name = classroom.ClassName, Description = classroom.ClassDescription });
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, CreateClassroomForm input)
    {
        await using var transaction = await access.LockAsync(id);
        if (!ClassroomRoles.CanManageMembers(await access.RoleAsync(id, UserId))) return NotFound();
        ViewData["ClassId"] = id;
        if (!ModelState.IsValid) return View("Create", input);

        var classroom = await db.Classrooms.SingleAsync(c => c.ClassID == id);
        classroom.ClassName = input.Name.Trim();
        classroom.ClassDescription = input.Description?.Trim();
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        TempData["Status"] = "Classroom updated.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> RegenerateJoinCode(int id, string currentCode, int? subjectId)
    {
        for (var attempt = 0; attempt < 5; attempt++)
        {
            await using var transaction = await access.LockAsync(id);
            if (!ClassroomRoles.CanManageMembers(await access.RoleAsync(id, UserId))) return NotFound();

            var classroom = await db.Classrooms.SingleAsync(c => c.ClassID == id);
            if (currentCode != classroom.JoinCode)
            {
                TempData["Status"] = "The code has already changed. Use the code shown below.";
                return RedirectToAction(nameof(Details), new { id, subjectId });
            }

            classroom.RegenerateJoinCode();
            try
            {
                await db.SaveChangesAsync();
                await transaction.CommitAsync();
                TempData["Status"] = "Join code changed. Share the new code with anyone who still needs to join.";
                return RedirectToAction(nameof(Details), new { id, subjectId });
            }
            catch (DbUpdateException error) when (ClassroomAccess.ViolatesUniqueIndex(error, "IX_Classrooms_JoinCode"))
            {
                db.ChangeTracker.Clear();
            }
        }

        TempData["Status"] = "The join code could not be changed. The current code still works.";
        return RedirectToAction(nameof(Details), new { id, subjectId });
    }

    [HttpGet]
    public IActionResult Join() => RedirectToAction(nameof(Index), new { join = true });

    [HttpPost]
    public async Task<IActionResult> Join(JoinClassroomForm input)
    {
        if (!ModelState.IsValid) return InvalidCode();

        // Join codes must match exactly even on case-insensitive SQL Server instances.
        var code = input.Code.Trim();
        var id = await db.Classrooms.Where(c => c.DeletedAt == null &&
            EF.Functions.Collate(c.JoinCode, "Latin1_General_100_BIN2") == code)
            .Select(c => (int?)c.ClassID).SingleOrDefaultAsync();
        if (id is null)
            return InvalidCode();

        await using var transaction = await access.LockAsync(id.Value);
        // A manager may have changed the code while this request waited for the lock.
        var currentCode = await db.Classrooms.Where(c => c.ClassID == id && c.DeletedAt == null)
            .Select(c => c.JoinCode).SingleOrDefaultAsync();
        if (currentCode != code)
            return InvalidCode();

        var joined = await db.ClassroomMembers.FindAsync(UserId, id.Value) is null;
        if (joined)
        {
            db.ClassroomMembers.Add(new ClassroomMember(UserId, id.Value, ClassroomRoles.Student));
            await db.SaveChangesAsync();
            TempData["Status"] = "You joined the classroom.";
        }

        await transaction.CommitAsync();
        if (joined && await db.Subjects.AnyAsync(s => s.ClassID == id))
            return RedirectToAction(nameof(Options), new { id });
        return RedirectToAction(nameof(Details), new { id });
    }

    private IActionResult InvalidCode()
    {
        TempData["JoinError"] = "Check your join code and try again. It must match exactly.";
        return RedirectToAction(nameof(Index), new { join = true });
    }

    public async Task<IActionResult> Details(int id, int? subjectId)
    {
        var role = await access.RoleAsync(id, UserId);
        if (role is null)
        {
            TempData["Status"] = "That classroom is unavailable.";
            return RedirectToAction(nameof(Index));
        }

        var classroom = await db.Classrooms.SingleAsync(c => c.ClassID == id);
        var subjects = await access.SubjectsFor(UserId).Where(subject => subject.ClassID == id)
            .OrderBy(subject => subject.SubjectName).ThenBy(subject => subject.SubjectID).ToListAsync();
        var selected = subjects.SingleOrDefault(subject => subject.SubjectID == subjectId);
        if (subjectId is not null && selected is null)
            return NotFound();

        var active = feed.ForUser(UserId).Where(item => item.Classroom.ClassID == id && item.ArchivedAt == null);
        if (selected is not null)
            active = active.Where(item => item.Subject.SubjectID == selected.SubjectID);
        var items = await active.OrderBy(item => item.Post is Event && ((Event)item.Post).ScheduleWeek != null ? 1 : 0)
            .ThenBy(item => item.Post is Event && ((Event)item.Post).ScheduleWeek != null ? ((Event)item.Post).StartsAt : (DateTime?)null)
            .ThenByDescending(item => item.Post.CreatedAt).ThenByDescending(item => item.Post.PostID).ToListAsync();
        if (selected != null)
        {
            var now = clock.GetUtcNow().UtcDateTime;
            var monday = ScheduleService.Monday(now, classroom.TimeZoneId);
            var until = monday.AddDays(7 * ClassCalendar.Weeks);
            var plans = await db.Schedules.AsNoTracking().Include(s => s.Meetings)
                .Where(s => s.SubjectID == selected.SubjectID &&
                    (s.WeekOf == null || (s.WeekOf >= monday && s.WeekOf < until))).ToListAsync();
            ViewData["Calendar"] = new ClassCalendar(selected, monday, plans,
                ClassroomRoles.IsRepresentative(role), ClassroomTime.Local(now, classroom.TimeZoneId));
        }
        return View(new ClassroomPage(classroom, role, UserId, subjects, items, selected));
    }

    [HttpGet]
    public async Task<IActionResult> Options(int id)
    {
        var role = await access.RoleAsync(id, UserId);
        if (role is null) return NotFound();

        var selected = await db.SubjectEnrollments.Where(e => e.ClassID == id && e.UserID == UserId)
            .Select(e => e.SubjectID).ToArrayAsync();
        return View(await OptionsPage(id, role, new SubjectChoices { AllSubjects = selected.Length == 0, SubjectIds = selected }));
    }

    private async Task<ClassOptionsPage> OptionsPage(int id, string role, SubjectChoices choices)
    {
        var classroom = await db.Classrooms.SingleAsync(c => c.ClassID == id);
        var subjects = await db.Subjects.Where(s => s.ClassID == id)
            .OrderBy(s => s.SubjectName).ThenBy(s => s.SubjectID).ToListAsync();
        return new ClassOptionsPage(classroom, role, subjects, choices);
    }

    [HttpPost]
    public async Task<IActionResult> Options(int id, SubjectChoices choices)
    {
        await using var transaction = await access.LockAsync(id);
        var role = await access.RoleAsync(id, UserId);
        if (role is null) return NotFound();

        var page = await OptionsPage(id, role, choices);
        var error = choices.Check(page.Subjects.Select(s => s.SubjectID).ToArray());
        if (error != null) ModelState.AddModelError("", error);
        if (!ModelState.IsValid) return View(page);

        var current = await db.SubjectEnrollments.Where(e => e.UserID == UserId && e.ClassID == id).ToListAsync();
        HashSet<int> wanted = choices.AllSubjects == true ? [] : choices.SubjectIds.ToHashSet();
        db.SubjectEnrollments.RemoveRange(current.Where(e => !wanted.Contains(e.SubjectID)));
        foreach (var subjectId in wanted.Except(current.Select(e => e.SubjectID)))
            db.SubjectEnrollments.Add(new SubjectEnrollment { UserID = UserId, ClassID = id, SubjectID = subjectId });

        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        TempData["Status"] = "Your subjects have been updated.";
        return RedirectToAction(nameof(Details), new { id });
    }

    public async Task<IActionResult> Members(int id)
    {
        var role = await access.RoleAsync(id, UserId);
        if (!ClassroomRoles.CanManageMembers(role))
            return NotFound();

        var classroom = await db.Classrooms.SingleAsync(c => c.ClassID == id);
        var entries = await (from member in db.ClassroomMembers
            join user in db.Users on member.UserID equals user.Id
            where member.ClassID == id
            orderby member.JoinedAt, user.Id
            select new { User = user, member.UserRole }).ToListAsync();
        return View(new MembersPage(classroom, role!, entries
            .Select(row => new MemberRow(row.User.Id, row.User.FullName, row.UserRole)).ToList()));
    }

    [HttpPost]
    public async Task<IActionResult> ChangeRole(int id, string memberId, string role)
    {
        await using var transaction = await access.LockAsync(id);
        var actor = await access.RoleAsync(id, UserId);
        var member = await db.ClassroomMembers.FindAsync(memberId, id);
        if (member is null || memberId == UserId || !ClassroomRoles.CanManageMember(actor, member.UserRole))
            return NotFound();

        if (!(role is ClassroomRoles.Student or ClassroomRoles.Beadle or ClassroomRoles.Admin)
            || actor != ClassroomRoles.Owner && role != ClassroomRoles.Student)
            return BadRequest("This role assignment is unavailable.");

        member.UserRole = role;
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        TempData["Status"] = "Member role updated.";
        return RedirectToAction(nameof(Members), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> RemoveMember(int id, string memberId)
    {
        await using var transaction = await access.LockAsync(id);
        var actor = await access.RoleAsync(id, UserId);
        var member = await db.ClassroomMembers.FindAsync(memberId, id);
        if (member is null || memberId == UserId || !ClassroomRoles.CanManageMember(actor, member.UserRole))
            return NotFound();

        db.ClassroomMembers.Remove(member);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        TempData["Status"] = "Member removed.";
        return RedirectToAction(nameof(Members), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> Leave(int id)
    {
        await using var transaction = await access.LockAsync(id);
        var role = await access.RoleAsync(id, UserId);
        if (role is null)
            return NotFound();
        if (role == ClassroomRoles.Owner)
        {
            TempData["Status"] = "Transfer ownership before leaving this classroom.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var member = await db.ClassroomMembers.FindAsync(UserId, id);
        db.ClassroomMembers.Remove(member!);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        TempData["Status"] = "You left the classroom.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Transfer(int id, string memberId)
    {
        await using var transaction = await access.LockAsync(id);
        if (await access.RoleAsync(id, UserId) != ClassroomRoles.Owner)
            return NotFound();

        var incoming = await db.ClassroomMembers.FindAsync(memberId, id);
        if (incoming?.UserRole != ClassroomRoles.Admin)
        {
            TempData["Status"] = "Choose a current Admin to receive ownership.";
            return RedirectToAction(nameof(Members), new { id });
        }

        var outgoing = (await db.ClassroomMembers.FindAsync(UserId, id))!;
        outgoing.UserRole = ClassroomRoles.Admin;
        await db.SaveChangesAsync();
        incoming.UserRole = ClassroomRoles.Owner;
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        TempData["Status"] = "Ownership transferred.";
        return RedirectToAction(nameof(Members), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        if (!ClassroomRoles.CanManageMembers(await access.RoleAsync(id, UserId)))
            return NotFound();

        return View(await db.Classrooms.SingleAsync(c => c.ClassID == id));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id, bool confirmed)
    {
        await using var transaction = await access.LockAsync(id);
        if (!ClassroomRoles.CanManageMembers(await access.RoleAsync(id, UserId)))
            return NotFound();

        var classroom = await db.Classrooms.SingleAsync(c => c.ClassID == id);
        if (!confirmed)
        {
            ModelState.AddModelError("", "Confirm that you want to delete the classroom.");
            return View(classroom);
        }

        classroom.DeletedAt = clock.GetUtcNow().UtcDateTime;
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        TempData["Status"] = "Classroom deleted.";
        return RedirectToAction(nameof(Index));
    }
}
