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
public class NotificationsController(ApplicationDbContext db, ClassroomAccess access, ClassroomFeed feed,
    MessageAccess messages, TimeProvider clock) : Controller
{
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    private IQueryable<Notification> Inbox() =>
        from notice in db.Notifications
        join member in access.ActiveMemberships(UserId) on notice.ClassId equals member.ClassID
        where notice.RecipientId == UserId &&
            (notice.ThreadId == null || messages.VisibleTo(UserId).Any(t => t.Id == notice.ThreadId))
        select notice;

    [HttpGet]
    public async Task<IActionResult> Live()
    {
        var unread = Inbox().Where(n => n.ReadAt == null);
        var latest = await unread.OrderByDescending(n => n.Id)
            .Select(n => new { n.Id, n.Summary, Count = unread.Count() }).FirstOrDefaultAsync();
        return Json(new { user = UserId, count = latest?.Count ?? 0, id = latest?.Id ?? 0, summary = latest?.Summary });
    }

    public async Task<IActionResult> Index(bool listOnly = false)
    {
        var notices = await Inbox().OrderBy(n => n.ReadAt != null)
            .ThenByDescending(n => n.CreatedAt).ThenByDescending(n => n.Id).ToListAsync();
        if (listOnly) return PartialView("_Inbox", notices);
        return View(notices);
    }

    [HttpPost]
    public async Task<IActionResult> Read(long id, bool open)
    {
        var notice = await Inbox().SingleOrDefaultAsync(item => item.Id == id);
        if (notice is null)
            return NotFound();

        var now = clock.GetUtcNow().UtcDateTime;
        await Inbox().Where(item => item.Id == id && item.ReadAt == null)
            .ExecuteUpdateAsync(update => update.SetProperty(item => item.ReadAt, (DateTime?)now));
        if (!open)
            return RedirectToAction(nameof(Index));

        if (notice.ThreadId is Guid threadId && await messages.VisibleTo(UserId).AnyAsync(thread => thread.Id == threadId))
            return RedirectToAction("Thread", "Messages", new { id = threadId });
        if (notice.PostId is int postId && await feed.ForUser(UserId).AnyAsync(item => item.Post.PostID == postId))
            return RedirectToAction("Details", "Posts", new { id = postId });

        TempData["Status"] = "This item is no longer available.";
        return RedirectToAction(nameof(Index));
    }
}
