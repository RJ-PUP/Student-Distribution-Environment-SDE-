using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Student_Distribution_Environment.Data;
using Student_Distribution_Environment.Models;

namespace Student_Distribution_Environment.Areas.Identity.Pages.Account.Manage;

[Authorize]
public class DeletePersonalDataModel(ApplicationDbContext db, UserManager<ApplicationUser> users,
    SignInManager<ApplicationUser> signIn) : PageModel
{
    [BindProperty, Required, DataType(DataType.Password)]
    public string Password { get; set; } = "";

    public bool HasLinkedRecords { get; private set; }

    // Archived posts and closed classrooms can still reference the account.
    private Task<bool> IsLinkedAsync(string id) => db.Users.AnyAsync(user => user.Id == id &&
        (db.ClassroomMembers.Any(m => m.UserID == user.Id) ||
         db.Subjects.Any(s => s.CreatorId == user.Id) ||
         db.Posts.Any(p => p.AuthorId == user.Id) ||
         db.PostStatuses.Any(s => s.UserId == user.Id) ||
         db.MessageThreads.Any(t => t.SenderId == user.Id || t.RepresentativeId == user.Id)));

    public async Task OnGetAsync() => HasLinkedRecords = await IsLinkedAsync(users.GetUserId(User)!);

    public async Task<IActionResult> OnPostAsync()
    {
        var user = await users.GetUserAsync(User);
        if (user is null) return Challenge();
        HasLinkedRecords = await IsLinkedAsync(user.Id);
        if (HasLinkedRecords || !ModelState.IsValid) return Page();

        if (!await users.CheckPasswordAsync(user, Password))
        {
            ModelState.AddModelError(nameof(Password), "The password is incorrect.");
            return Page();
        }

        try
        {
            var result = await users.DeleteAsync(user);
            if (!result.Succeeded)
            {
                ModelState.AddModelError("", "Your account could not be deleted. Reload the page and try again.");
                return Page();
            }
        }
        catch (DbUpdateException error) when (error.GetBaseException() is SqlException { Number: 547 })
        {
            // Another request linked the account after the check.
            HasLinkedRecords = true;
            return Page();
        }

        await signIn.SignOutAsync();
        return LocalRedirect("~/");
    }
}
