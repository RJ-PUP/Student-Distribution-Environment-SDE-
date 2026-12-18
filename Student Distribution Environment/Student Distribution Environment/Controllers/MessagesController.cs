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
public class MessagesController(ApplicationDbContext db, ClassroomAccess access, MessageAccess messages, TimeProvider clock) : Controller
{
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    public async Task<IActionResult> Index()
    {
        var rows = await (
            from thread in messages.VisibleTo(UserId).AsNoTracking()
            join classroom in db.Classrooms on thread.ClassId equals classroom.ClassID
            let otherId = thread.SenderId == UserId ? thread.RepresentativeId : thread.IsAnonymous ? null : thread.SenderId
            join other in db.Users on otherId equals other.Id into people
            from other in people.DefaultIfEmpty()
            orderby thread.LastMessageAt descending
            select new
            {
                thread.Id, classroom.ClassName, thread.LastMessageAt,
                First = other == null ? null : other.FirstName,
                Middle = other == null ? null : other.MiddleName,
                Last = other == null ? null : other.LastName
            }).ToListAsync();
        ViewData["Classes"] = await (
            from member in access.ActiveMemberships(UserId)
            join classroom in db.Classrooms on member.ClassID equals classroom.ClassID
            orderby classroom.ClassName
            select new ClassroomRow(classroom.ClassID, classroom.ClassName, null, member.UserRole)).ToListAsync();

        return View(rows.Select(row => new ThreadSummary(row.Id, row.ClassName,
            row.First is null ? "Anonymous student" : Name(row.First, row.Middle, row.Last), row.LastMessageAt)).ToList());
    }

    [HttpGet]
    public async Task<IActionResult> Start(int id)
    {
        if (await access.RoleAsync(id, UserId) is null)
            return NotFound();

        return await StartFormAsync(id, new StartMessageForm { Anonymous = false });
    }

    [HttpPost]
    public async Task<IActionResult> Start(int id, StartMessageForm input)
    {
        await using var transaction = await access.LockAsync(id);
        if (await access.RoleAsync(id, UserId) is null)
            return NotFound();

        if (input.Recipient == UserId || !ClassroomRoles.IsRepresentative(await access.RoleAsync(id, input.Recipient)))
            ModelState.AddModelError(nameof(input.Recipient), "Choose a current representative from this classroom.");
        if (!ModelState.IsValid)
            return await StartFormAsync(id, input);

        var now = clock.GetUtcNow().UtcDateTime;
        var thread = new MessageThread
        {
            ClassId = id, SenderId = UserId, RepresentativeId = input.Recipient,
            IsAnonymous = input.Anonymous == true, LastMessageAt = now
        };
        db.MessageThreads.Add(thread);
        db.Messages.Add(new ClassroomMessage { ThreadId = thread.Id, Body = input.Body.Trim(), SentAt = now });
        db.Notifications.Add(Notification.ForThread(input.Recipient, id, thread.Id,
            thread.IsAnonymous ? "New anonymous question" : "New classroom message", now));
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return RedirectToAction(nameof(Thread), new { id = thread.Id });
    }

    public async Task<IActionResult> Thread(Guid id)
    {
        var thread = await messages.VisibleTo(UserId).SingleOrDefaultAsync(item => item.Id == id);
        return thread is null ? NotFound() : await ThreadViewAsync(thread, new ReplyForm());
    }

    [HttpPost]
    public async Task<IActionResult> Reply(Guid id, ReplyForm input)
    {
        var classId = await messages.VisibleTo(UserId).Where(item => item.Id == id)
            .Select(item => (int?)item.ClassId).SingleOrDefaultAsync();
        if (classId is null)
            return NotFound();

        await using var transaction = await access.LockAsync(classId.Value);
        var thread = await messages.VisibleTo(UserId).SingleOrDefaultAsync(item => item.Id == id);
        if (thread is null)
            return NotFound();
        if (!ModelState.IsValid)
            return await ThreadViewAsync(thread, input);

        var now = clock.GetUtcNow().UtcDateTime;
        var fromRepresentative = thread.RepresentativeId == UserId;
        db.Messages.Add(new ClassroomMessage
        {
            ThreadId = thread.Id, FromRepresentative = fromRepresentative, Body = input.Body.Trim(), SentAt = now
        });
        thread.LastMessageAt = now;
        db.Notifications.Add(Notification.ForThread(fromRepresentative ? thread.SenderId : thread.RepresentativeId,
            thread.ClassId, thread.Id, "New classroom reply", now));
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return RedirectToAction(nameof(Thread), new { id });
    }

    private async Task<IActionResult> StartFormAsync(int classId, StartMessageForm input)
    {
        var classroom = await db.Classrooms.FindAsync(classId);
        var list = await (
            from member in db.ClassroomMembers
            join account in db.Users on member.UserID equals account.Id
            where member.ClassID == classId && member.UserID != UserId
                && (member.UserRole == ClassroomRoles.Owner || member.UserRole == ClassroomRoles.Admin || member.UserRole == ClassroomRoles.Beadle)
            orderby account.FirstName, account.LastName
            select new { Account = account, member.UserRole }).ToListAsync();
        ViewData["Classroom"] = classroom;
        ViewData["Recipients"] = list.Select(item =>
            new RepresentativeOption(item.Account.Id, item.Account.FullName, item.UserRole)).ToList();
        return View("Start", input);
    }

    private async Task<IActionResult> ThreadViewAsync(MessageThread thread, ReplyForm input)
    {
        var viewerIsSender = thread.SenderId == UserId;
        var senderName = thread.IsAnonymous ? "Anonymous student" : (await db.Users.FindAsync(thread.SenderId))!.FullName;
        var representative = (await db.Users.FindAsync(thread.RepresentativeId))!.FullName;
        var classroom = (await db.Classrooms.FindAsync(thread.ClassId))!;
        var rows = await db.Messages.Where(message => message.ThreadId == thread.Id).OrderBy(message => message.Id)
            .Select(message => new MessageRow(message.FromRepresentative
                ? viewerIsSender ? representative : "You"
                : viewerIsSender ? "You" : senderName, message.Body, message.SentAt,
                message.FromRepresentative != viewerIsSender)).ToListAsync();

        ViewData["Thread"] = new ThreadDetails(thread.Id, classroom.ClassName,
            viewerIsSender ? representative : senderName, thread.IsAnonymous, viewerIsSender, rows);
        return View("Thread", input);
    }

    private static string Name(string? first, string? middle, string? last) =>
        string.Join(" ", new[] { first, middle, last }.Where(value => !string.IsNullOrWhiteSpace(value)));
}
