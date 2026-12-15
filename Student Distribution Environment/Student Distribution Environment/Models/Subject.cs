using System.ComponentModel.DataAnnotations;

namespace Student_Distribution_Environment.Models;

public class Subject
{
    [Key]
    public int SubjectID { get; set; }
    public int ClassID { get; set; }
    [Required]
    public string CreatorId { get; set; } = "";
    [Required, Display(Name = "Subject name")]
    public string SubjectName { get; set; } = "";
    [Required, Display(Name = "Subject code")]
    public string SubjectCode { get; set; } = "";
    [DataType(DataType.MultilineText), Display(Name = "Description")]
    public string? SubjectDescription { get; set; }
    public DateTime CreatedAt { get; set; }
}
