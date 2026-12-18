using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Student_Distribution_Environment.Models;

namespace Student_Distribution_Environment.Areas.Identity.Pages.Account.Manage;

[Authorize]
public class IndexModel(UserManager<ApplicationUser> users) : PageModel
{
    [BindProperty] public ProfileFields Input { get; set; } = new();
    public string StudentNumber { get; private set; } = "";
    public string Email { get; private set; } = "";

    public async Task<IActionResult> OnGetAsync()
    {
        var user = await users.GetUserAsync(User);
        if (user is null)
            return Challenge();

        SetAccountLabels(user);
        Input = new ProfileFields
        {
            FirstName = user.FirstName, LastName = user.LastName,
            MiddleName = user.MiddleName, Course = user.Course
        };
        return Page();
    }

    public IActionResult OnPostAppearance(string theme, string textSize)
    {
        if (theme is not ("light" or "dark") || textSize is not ("small" or "medium" or "large"))
            return BadRequest();

        var options = new CookieOptions
        {
            HttpOnly = true, Secure = Request.IsHttps, SameSite = SameSiteMode.Lax,
            MaxAge = TimeSpan.FromDays(365), Path = "/"
        };
        Response.Cookies.Append("theme", theme, options);
        Response.Cookies.Append("textSize", textSize, options);
        TempData["Status"] = "Appearance saved.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        var user = await users.GetUserAsync(User);
        if (user is null)
            return Challenge();

        SetAccountLabels(user);
        if (!ModelState.IsValid)
            return Page();

        user.FirstName = Input.FirstName.Trim();
        user.LastName = Input.LastName.Trim();
        user.MiddleName = Input.MiddleName?.Trim();
        user.Course = Input.Course?.Trim();

        var result = await users.UpdateAsync(user);
        if (result.Succeeded)
        {
            TempData["Status"] = "Profile saved.";
            return RedirectToPage();
        }

        foreach (var error in result.Errors)
            ModelState.AddModelError("", error.Description);
        return Page();
    }

    private void SetAccountLabels(ApplicationUser user)
    {
        StudentNumber = user.StudentID;
        Email = user.Email ?? "";
    }
}
