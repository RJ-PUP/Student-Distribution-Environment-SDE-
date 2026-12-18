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
public class PostsController(ApplicationDbContext db, ClassroomAccess access, ClassroomFeed feed, TimeProvider clock) : Controller
{
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    public async Task<IActionResult> Details(int id)
    {
        var item = await feed.ForUser(UserId).SingleOrDefaultAsync(row => row.Post.PostID == id);
        if (item is null)
            return NotFound();

        var user = await db.Users.FindAsync(item.Post.AuthorId);
        var role = await access.RoleAsync(item.Classroom.ClassID, UserId);
        return View(new PostDetails(item, user?.FullName ?? "Class member",
            item.Post is Event { ScheduleWeek: not null } ? ClassroomRoles.IsRepresentative(role) :
                ClassroomRoles.CanManageSubject(role, UserId, item.Subject.CreatorId)));
    }

    [HttpGet]
    public async Task<IActionResult> Create(int id)
    {
        var subject = await db.Subjects.FindAsync(id);
        if (subject is null || !await CanManageAsync(subject))
            return NotFound();

        return Editor(new PostForm(), subject, (await db.Classrooms.FindAsync(subject.ClassID))!);
    }

    [HttpPost]
    public async Task<IActionResult> Create(int id, PostForm input)
    {
        var subject = await db.Subjects.FindAsync(id);
        if (subject is null)
            return NotFound();

        await using var transaction = await access.LockAsync(subject.ClassID);
        if (!await CanManageAsync(subject))
            return NotFound();

        var classroom = (await db.Classrooms.FindAsync(subject.ClassID))!;
        ValidateDates(input, classroom.TimeZoneId);
        if (!ModelState.IsValid)
            return Editor(input, subject, classroom);

        var now = clock.GetUtcNow().UtcDateTime;
        Post post = input.Kind switch
        {
            PostKind.Announcement => new Announcement(),
            PostKind.Task => new ClassTask(),
            PostKind.Event => new Event(),
            _ => throw new InvalidOperationException("Unknown post kind.")
        };
        post.SubjectID = id;
        post.AuthorId = UserId;
        post.CreatedAt = now;
        Apply(post, input, classroom.TimeZoneId, now);
        db.Posts.Add(post);
        await db.SaveChangesAsync();
        await NotifyAnnouncementAsync(post, classroom.ClassID, now, false);
        await transaction.CommitAsync();
        TempData["Status"] = "Post published.";
        return RedirectToAction(nameof(Details), new { id = post.PostID });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var item = await feed.ForUser(UserId).SingleOrDefaultAsync(row => row.Post.PostID == id);
        if (item is null || item.Post is Event { ScheduleWeek: not null } || !await CanManageAsync(item.Subject))
            return NotFound();

        var zone = item.Classroom.TimeZoneId;
        var input = new PostForm { Kind = item.Post.Kind, Title = item.Post.PostTitle, Content = item.Post.PostDescription };
        switch (item.Post)
        {
            case Announcement { UntilAt: DateTime until }:
                input.Until = ClassroomTime.Local(until, zone);
                break;
            case ClassTask task:
                input.Due = ClassroomTime.Local(task.DueAt, zone);
                break;
            case Event entry:
                input.Starts = ClassroomTime.Local(entry.StartsAt, zone);
                input.Ends = entry.EndsAt is DateTime end ? ClassroomTime.Local(end, zone) : null;
                input.Location = entry.Location;
                break;
        }
        return Editor(input, item.Subject, item.Classroom, id);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, PostForm input)
    {
        var classId = await FindClassIdAsync(id);
        if (classId is null)
            return NotFound();

        await using var transaction = await access.LockAsync(classId.Value);
        var item = await feed.ForUser(UserId).SingleOrDefaultAsync(row => row.Post.PostID == id);
        if (item is null || item.Post is Event { ScheduleWeek: not null } || !await CanManageAsync(item.Subject))
            return NotFound();

        input.Kind = item.Post.Kind;
        ModelState.Remove(nameof(PostForm.Kind));
        ValidateDates(input, item.Classroom.TimeZoneId);
        if (!ModelState.IsValid)
            return Editor(input, item.Subject, item.Classroom, id);

        var now = clock.GetUtcNow().UtcDateTime;
        Apply(item.Post, input, item.Classroom.TimeZoneId, now);
        await NotifyAnnouncementAsync(item.Post, item.Classroom.ClassID, now, true);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        TempData["Status"] = "Post updated.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> Remove(int id)
    {
        var classId = await FindClassIdAsync(id);
        if (classId is null)
            return NotFound();

        await using var transaction = await access.LockAsync(classId.Value);
        var item = await feed.ForUser(UserId).SingleOrDefaultAsync(row => row.Post.PostID == id);
        if (item is null || item.Post is Event { ScheduleWeek: not null } || !await CanManageAsync(item.Subject))
            return NotFound();

        item.Post.RemovedAt = clock.GetUtcNow().UtcDateTime;
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        TempData["Status"] = "Post removed.";
        return RedirectToAction("Details", "Classrooms", new { id = classId, subjectId = item.Subject.SubjectID });
    }

    public async Task<IActionResult> Archive()
    {
        ViewData["AutoArchive"] = await db.Users.Where(u => u.Id == UserId).Select(u => u.AutoArchive).SingleAsync();
        return View(await feed.ForUser(UserId).Where(item => item.ArchivedAt != null)
            .OrderByDescending(item => item.ArchivedAt).ThenByDescending(item => item.Post.PostID).ToListAsync());
    }

    [HttpPost]
    public async Task<IActionResult> AutoArchive(bool enabled)
    {
        await db.Users.Where(user => user.Id == UserId).ExecuteUpdateAsync(update =>
            update.SetProperty(user => user.AutoArchive, enabled));
        TempData["Status"] = enabled ? "Automatic archiving is on." : "Automatic archiving is off.";
        return RedirectToAction(nameof(Archive));
    }

    [HttpPost]
    public async Task<IActionResult> SetArchive(int id, bool archive, string? returnUrl)
    {
        if (!ModelState.IsValid)
            return BadRequest();

        var classId = await FindClassIdAsync(id);
        if (classId is null)
            return NotFound();

        await using var transaction = await access.LockAsync(classId.Value);
        var item = await feed.ForUser(UserId).SingleOrDefaultAsync(row => row.Post.PostID == id);
        if (item is null)
            return NotFound();

        var status = await db.PostStatuses.FindAsync(UserId, id);
        if (status is null && (archive || item.ArchivedAt != null))
        {
            status = new PostStatus { UserId = UserId, PostID = id };
            db.PostStatuses.Add(status);
        }

        if (status != null && (archive || item.ArchivedAt != null))
        {
            var now = clock.GetUtcNow().UtcDateTime;
            DateTime? end = item.Post switch
            {
                ClassTask task => task.DueAt,
                Event entry => entry.EndsAt,
                Announcement news => news.UntilAt,
                _ => null
            };
            status.SetArchived(archive, now, end <= now ? end : null);
            await db.SaveChangesAsync();
        }
        await transaction.CommitAsync();
        TempData["Status"] = archive ? "Archived for you." : "Restored to your active posts.";
        return Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl) : RedirectToAction(nameof(Details), new { id });
    }

    private async Task<bool> CanManageAsync(Subject subject) =>
        ClassroomRoles.CanManageSubject(await access.RoleAsync(subject.ClassID, UserId), UserId, subject.CreatorId);

    private Task<int?> FindClassIdAsync(int id) => (
        from post in db.Posts
        join subject in db.Subjects on post.SubjectID equals subject.SubjectID
        where post.PostID == id && post.RemovedAt == null
        select (int?)subject.ClassID).SingleOrDefaultAsync();

    private IActionResult Editor(PostForm input, Subject subject, Classroom classroom, int? postId = null)
    {
        ViewData["Subject"] = subject;
        ViewData["Classroom"] = classroom;
        ViewData["PostId"] = postId;
        return View("Edit", input);
    }

    private void ValidateDates(PostForm input, string zone)
    {
        switch (input.Kind)
        {
            case PostKind.Announcement:
                ValidateDate(nameof(input.Until), input.Until, zone, false);
                break;
            case PostKind.Task:
                ValidateDate(nameof(input.Due), input.Due, zone, true);
                break;
            case PostKind.Event:
                var start = ValidateDate(nameof(input.Starts), input.Starts, zone, true);
                var end = ValidateDate(nameof(input.Ends), input.Ends, zone, false);
                if (end is not null && start is not null && end <= start)
                    ModelState.AddModelError(nameof(input.Ends), "The event must end after it starts.");
                if (string.IsNullOrWhiteSpace(input.Location))
                    ModelState.AddModelError(nameof(input.Location), "Enter a location.");
                break;
        }
    }

    private DateTime? ValidateDate(string field, DateTime? input, string zone, bool required)
    {
        if (input is null && required)
            ModelState.AddModelError(field, "Enter a date and time.");

        var utc = ClassroomTime.Utc(input, zone);
        if (input is not null && utc is null)
            ModelState.AddModelError(field, "Choose an unambiguous time in the classroom timezone.");
        return utc;
    }

    private static void Apply(Post post, PostForm input, string zone, DateTime now)
    {
        post.PostTitle = input.Title.Trim();
        post.PostDescription = input.Content.Trim();
        post.UpdatedAt = now;
        switch (post)
        {
            case Announcement announcement:
                announcement.UntilAt = ClassroomTime.Utc(input.Until, zone);
                break;
            case ClassTask task:
                task.DueAt = ClassroomTime.Utc(input.Due, zone)!.Value;
                break;
            case Event entry:
                entry.StartsAt = ClassroomTime.Utc(input.Starts, zone)!.Value;
                entry.EndsAt = ClassroomTime.Utc(input.Ends, zone);
                entry.Location = input.Location!.Trim();
                break;
        }
    }

    private async Task NotifyAnnouncementAsync(Post post, int classId, DateTime now, bool updated)
    {
        if (post is not Announcement)
            return;
        var recipients = await db.ClassroomMembers.Where(member => member.ClassID == classId && member.UserID != UserId)
            .Select(member => member.UserID).ToListAsync();
        db.Notifications.AddRange(recipients.Select(recipient =>
            Notification.ForPost(recipient, classId, post.PostID, updated ? "Announcement updated" : "New announcement", now)));
        await db.SaveChangesAsync();
    }
}
