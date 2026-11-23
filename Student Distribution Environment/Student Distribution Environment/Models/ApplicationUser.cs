using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace Student_Distribution_Environment.Models
{
    public class ApplicationUser : IdentityUser
    {
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;

        [Required]
        public string StudentID { get; set; } = string.Empty;

        public string? MiddleName { get; set; }

        public string? Course { get; set; }


     }
}
