using System.Diagnostics;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Student_Distribution_Environment.Models;

namespace Student_Distribution_Environment.Controllers;

public class HomeController(UserManager<ApplicationUser> users) : Controller
{
    public async Task<IActionResult> Index()
    {
        var student = User.Identity?.IsAuthenticated == true ? await users.GetUserAsync(User) : null;
        return View(model: student?.FullName);
    }

    public IActionResult Privacy() => View();

    [IgnoreAntiforgeryToken]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() =>
        View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}
