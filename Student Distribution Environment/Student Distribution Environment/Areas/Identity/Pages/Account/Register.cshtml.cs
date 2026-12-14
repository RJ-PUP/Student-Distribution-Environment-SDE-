using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Student_Distribution_Environment.Models;

namespace Student_Distribution_Environment.Areas.Identity.Pages.Account;

[AllowAnonymous]
public class RegisterModel(UserManager<ApplicationUser> users) : PageModel
{
    [BindProperty] public RegistrationFields Input { get; set; } = new();
    public string ReturnUrl { get; private set; } = "/";

    public class RegistrationFields : ProfileFields
    {
        [Required, StringLength(64), Display(Name = "Student number")]
        public string StudentNumber { get; set; } = "";

        [Required, EmailAddress, StringLength(256)]
        public string Email { get; set; } = "";

        [Required, DataType(DataType.Password), StringLength(128)]
        public string Password { get; set; } = "";

        [Required, DataType(DataType.Password), Compare(nameof(Password)), Display(Name = "Confirm password")]
        public string ConfirmPassword { get; set; } = "";
    }

    public void OnGet(string? returnUrl) => ReturnUrl = Url.IsLocalUrl(returnUrl) ? returnUrl : "/";

    public async Task<IActionResult> OnPostAsync(string? returnUrl)
    {
        OnGet(returnUrl);
        if (!ModelState.IsValid)
            return Page();

        var email = Input.Email.Trim();
        var user = new ApplicationUser(Input.StudentNumber.Trim(), email, Input.FirstName.Trim(),
            Input.LastName.Trim(), Input.Course?.Trim(), Input.MiddleName?.Trim()) { UserName = email };
        var result = await users.CreateAsync(user, Input.Password);
        if (result.Succeeded)
        {
            TempData["Status"] = "Account created. Sign in to continue.";
            return RedirectToPage("./Login", new { returnUrl = ReturnUrl });
        }

        foreach (var error in result.Errors)
        {
            var field = error.Code.StartsWith("Password", StringComparison.Ordinal) ? nameof(Input.Password) :
                error.Code.Contains("Email", StringComparison.Ordinal) || error.Code.Contains("UserName", StringComparison.Ordinal)
                    ? nameof(Input.Email) : "";
            ModelState.AddModelError(field.Length == 0 ? "" : $"Input.{field}", error.Description);
        }
        return Page();
    }
}
