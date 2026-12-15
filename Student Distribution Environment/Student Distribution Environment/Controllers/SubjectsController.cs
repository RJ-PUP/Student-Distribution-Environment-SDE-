using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Student_Distribution_Environment.Data;
using Student_Distribution_Environment.Models;
using Student_Distribution_Environment.Services;

namespace Student_Distribution_Environment.Controllers;

[Authorize]
public class SubjectsController(ApplicationDbContext db, ClassroomAccess access, TimeProvider clock) : Controller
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

        var subject = new Subject
        {
            ClassID = id, CreatorId = UserId, SubjectName = input.Name.Trim(),
            SubjectCode = input.Code.Trim(), SubjectDescription = input.Description?.Trim(),
            CreatedAt = clock.GetUtcNow().UtcDateTime
        };
        db.Subjects.Add(subject);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        TempData["Status"] = "Subject added.";
        return RedirectToAction("Details", "Classrooms", new { id, subjectId = subject.SubjectID });
    }
}
