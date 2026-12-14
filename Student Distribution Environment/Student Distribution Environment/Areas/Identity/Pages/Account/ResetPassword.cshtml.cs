using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.WebUtilities;
using Student_Distribution_Environment.Models;

namespace Student_Distribution_Environment.Areas.Identity.Pages.Account;

[AllowAnonymous]
public class ResetPasswordModel(UserManager<ApplicationUser> users, IWebHostEnvironment environment) : PageModel
{
    [BindProperty] public ResetFields Input { get; set; } = new();
    [BindProperty(SupportsGet = true)] public string? Code { get; set; }

    public class ResetFields : PasswordFields
    {
        [System.ComponentModel.DataAnnotations.Required, System.ComponentModel.DataAnnotations.EmailAddress]
        [System.ComponentModel.DataAnnotations.StringLength(256)]
        public string Email { get; set; } = "";
    }

    public IActionResult OnGet() => environment.IsDevelopment() ? Page() : NotFound();

    public async Task<IActionResult> OnPostAsync()
    {
        if (!environment.IsDevelopment())
            return NotFound();
        if (!ModelState.IsValid)
            return Page();

        string? token = null;
        if (!string.IsNullOrEmpty(Code) && Code.Length <= 2048)
        {
            try { token = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(Code)); }
            catch (FormatException) { }
        }

        var user = token is null ? null : await users.FindByEmailAsync(Input.Email.Trim());
        if (token is not null && user is not null)
        {
            var result = await users.ResetPasswordAsync(user, token, Input.Password);
            if (result.Succeeded)
            {
                TempData["Status"] = "Password updated. Sign in with your new password.";
                return RedirectToPage("./Login");
            }

            if (result.Errors.All(error => error.Code.StartsWith("Password", StringComparison.Ordinal)))
            {
                foreach (var error in result.Errors)
                    ModelState.AddModelError("Input.Password", error.Description);
                return Page();
            }
        }

        ModelState.AddModelError("", "This reset link is invalid or has expired. Request a new link.");
        return Page();
    }
}
