namespace Student_Distribution_Environment.ViewModels
{
    public class ClassroomMembersViewModel
    {
        public string StudentName { get; set; } = string.Empty;
        public string YearLevel { get; set; } = string.Empty;
        public ClassroomCardViewModel Classroom { get; set; } = new();
        public List<ClassroomMemberViewModel> Members { get; set; } = new();
    }

    public class ClassroomMemberViewModel
    {
        public string UserID { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string StudentID { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public string CourseSection { get; set; } = string.Empty;
        public string? ProfileImageUrl { get; set; }
        public DateTime JoinedAt { get; set; }
    }
}