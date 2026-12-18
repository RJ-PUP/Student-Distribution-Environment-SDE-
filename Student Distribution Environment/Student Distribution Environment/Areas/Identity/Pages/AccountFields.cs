using System.ComponentModel.DataAnnotations;

namespace Student_Distribution_Environment.Areas.Identity.Pages;

public class ProfileFields
{
    [Required, StringLength(100), Display(Name = "First name")]
    public string FirstName { get; set; } = "";

    [StringLength(100), Display(Name = "Middle name (optional)")]
    public string? MiddleName { get; set; }

    [Required, StringLength(100), Display(Name = "Last name")]
    public string LastName { get; set; } = "";

    [StringLength(120), Display(Name = "Course (optional)")]
    public string? Course { get; set; }
}

public class EmailField
{
    [Required, EmailAddress, StringLength(256)]
    public string Email { get; set; } = "";
}

public class PasswordFields
{
    [Required, DataType(DataType.Password), StringLength(128)]
    public string Password { get; set; } = "";

    [Required, DataType(DataType.Password), Compare(nameof(Password)), Display(Name = "Confirm password")]
    public string ConfirmPassword { get; set; } = "";
}
