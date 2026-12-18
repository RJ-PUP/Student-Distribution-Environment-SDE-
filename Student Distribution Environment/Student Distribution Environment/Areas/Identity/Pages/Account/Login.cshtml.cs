using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Student_Distribution_Environment.Models;

namespace Student_Distribution_Environment.Areas.Identity.Pages.Account;

[AllowAnonymous]
public class LoginModel(SignInManager<ApplicationUser> signIn) : PageModel
{
    [BindProperty] public LoginFields Input { get; set; } = new();
    public string ReturnUrl { get; private set; } = "/";

    public class LoginFields : EmailField
    {
        [Required, DataType(DataType.Password), StringLength(128)]
        public string Password { get; set; } = "";

        [Display(Name = "Remember me")] public bool RememberMe { get; set; }
    }

    public void OnGet(string? returnUrl) => ReturnUrl = Url.IsLocalUrl(returnUrl) ? returnUrl : "/";

    public async Task<IActionResult> OnPostAsync(string? returnUrl)
    {
        OnGet(returnUrl);
        if (!ModelState.IsValid)
            return Page();

        var user = await signIn.UserManager.FindByEmailAsync(Input.Email.Trim());
        if (user is not null)
        {
            var result = await signIn.PasswordSignInAsync(user, Input.Password, Input.RememberMe, lockoutOnFailure: true);
            if (result.Succeeded)
                return LocalRedirect(ReturnUrl);
            if (result.RequiresTwoFactor)
                return RedirectToPage("./LoginWith2fa", new { returnUrl = ReturnUrl, rememberMe = Input.RememberMe });
        }

        ModelState.AddModelError("", "The email or password is incorrect.");
        return Page();
    }
}
