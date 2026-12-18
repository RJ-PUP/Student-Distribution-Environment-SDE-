using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Identity;

namespace Student_Distribution_Environment.Models;

public class ApplicationUser : IdentityUser
{
    public ApplicationUser(string studentID, string email, string firstName, string lastName,
        string? course = null, string? middleName = null)
    {
        StudentID = studentID;
        Email = email;
        FirstName = firstName;
        LastName = lastName;
        Course = course;
        MiddleName = middleName;
    }

    [Required, Display(Name = "Student number")]
    public string StudentID { get; private set; }
    [Required, Display(Name = "First name")]
    public string FirstName { get; set; }
    [Required, Display(Name = "Last name")]
    public string LastName { get; set; }
    public string? Course { get; set; }
    [Display(Name = "Middle name")]
    public string? MiddleName { get; set; }
    public bool AutoArchive { get; set; } = true;

    [NotMapped, Display(Name = "Full name")]
    public string FullName => string.Join(" ", new[] { FirstName, MiddleName, LastName }
        .Where(part => !string.IsNullOrWhiteSpace(part)));
}
