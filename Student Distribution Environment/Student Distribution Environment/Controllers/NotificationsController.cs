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
        where notice.RecipientId == UserId
        select notice;

    public async Task<IActionResult> Index() => View(await Inbox().OrderBy(notice => notice.ReadAt != null)
        .ThenByDescending(notice => notice.CreatedAt).ThenByDescending(notice => notice.Id).ToListAsync());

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
