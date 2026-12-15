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
            return View(new DashboardPage(null, false, []));

        var account = await db.Users.FindAsync(userId);
        var hasClasses = await access.ActiveMemberships(userId).AnyAsync();
        var active = await feed.ForUser(userId).Where(item => item.ArchivedAt == null)
            .OrderByDescending(item => item.Post.CreatedAt).ThenByDescending(item => item.Post.PostID).ToListAsync();
        return View(new DashboardPage(account?.FullName, hasClasses, active));
    }

    public IActionResult Privacy() => View();

    [IgnoreAntiforgeryToken]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() =>
        View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}
