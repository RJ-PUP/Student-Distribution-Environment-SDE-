using System.Diagnostics;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Student_Distribution_Environment.Data;
using Student_Distribution_Environment.Models;
using Student_Distribution_Environment.Services;

namespace Student_Distribution_Environment.Controllers;

public class HomeController(ApplicationDbContext db, ClassroomAccess access, ClassroomFeed feed) : Controller
{
    public async Task<IActionResult> Index()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId is null)
            return View(new DashboardPage(null, [], [], []));

        var account = await db.Users.FindAsync(userId);
        var classes = await access.ClassesFor(userId).ToListAsync();
        var active = await feed.ForUser(userId).Where(item => item.ArchivedAt == null)
            .OrderByDescending(item => item.Post.CreatedAt).ThenByDescending(item => item.Post.PostID).ToListAsync();
        var tasks = active.Where(item => item.Post is ClassTask)
            .OrderBy(item => ((ClassTask)item.Post).DueAt).ThenBy(item => item.Post.PostID).ToList();
        var updates = active.Where(item => item.Post is not ClassTask)
            .OrderBy(item => item.Post is Event { ScheduleWeek: not null })
            .ThenBy(item => item.Post is Event { ScheduleWeek: not null } meeting ? meeting.StartsAt : DateTime.MinValue)
            .ToList();

        return View(new DashboardPage(account?.FullName, classes, tasks, updates));
    }

    [IgnoreAntiforgeryToken]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() =>
        View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}
