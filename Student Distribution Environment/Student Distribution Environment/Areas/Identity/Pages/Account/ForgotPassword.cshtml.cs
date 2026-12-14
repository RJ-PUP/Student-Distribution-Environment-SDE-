using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.WebUtilities;
using Student_Distribution_Environment.Models;

namespace Student_Distribution_Environment.Areas.Identity.Pages.Account;

[AllowAnonymous]
public class ForgotPasswordModel(UserManager<ApplicationUser> users, IWebHostEnvironment environment,
    IConfiguration configuration) : PageModel
{
    [BindProperty] public EmailField Input { get; set; } = new();
    public bool Requested { get; private set; }

    private string? Inbox => configuration["LocalDemo:ResetInbox"];
    public bool Available => environment.IsDevelopment() && Path.IsPathFullyQualified(Inbox ?? "")
        && Path.GetRelativePath(environment.WebRootPath, Inbox!).Split(Path.DirectorySeparatorChar)[0] == "..";

    public async Task<IActionResult> OnPostAsync()
    {
        if (!Available || !ModelState.IsValid)
            return Page();

        var user = await users.FindByEmailAsync(Input.Email.Trim());
        if (user is not null)
        {
            var token = await users.GeneratePasswordResetTokenAsync(user);
            var code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
            var link = Url.Page("./ResetPassword", values: new { code });
            Directory.CreateDirectory(Inbox!);
            await System.IO.File.WriteAllTextAsync(Path.Combine(Inbox!, $"{Guid.NewGuid():N}.txt"),
                $"To: {user.Email}\nOpen on the local SDE site: {link}\n");
        }

        Requested = true;
        return Page();
    }
}
