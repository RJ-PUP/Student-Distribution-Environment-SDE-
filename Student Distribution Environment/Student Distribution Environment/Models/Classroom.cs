using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;

namespace Student_Distribution_Environment.Models;

public class Classroom
{
    private const string CodeCharacters = "AaBabCcDdEeFfGgHhiJjKkLMmNnoPpQqRrSsTtUuVvWwXxYyZz123456789_!*&%#@";

    private Classroom() { }

    public Classroom(string className, string? classDescription = null)
    {
        ClassName = className;
        ClassDescription = classDescription;
        RegenerateJoinCode();
        CreatedAt = DateTime.UtcNow;
    }

    [Key]
    public int ClassID { get; private set; }
    [Required, Display(Name = "Classroom name")]
    public string ClassName { get; set; } = "";
    [DataType(DataType.MultilineText), Display(Name = "Description")]
    public string? ClassDescription { get; set; }
    [Required, Display(Name = "Join code")]
    public string JoinCode { get; private set; } = "";
    public DateTime CreatedAt { get; private set; }
    public DateTime? DeletedAt { get; set; }
    [Required, Display(Name = "Classroom timezone")]
    public string TimeZoneId { get; set; } = Services.ClassroomTime.DefaultZone;

    public void RegenerateJoinCode()
    {
        var previous = JoinCode;
        do
        {
            JoinCode = RandomNumberGenerator.GetString(CodeCharacters, 7);
        } while (JoinCode == previous);
    }
}
