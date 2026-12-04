namespace Student_Distribution_Environment.ViewModels
{
    public class ClassroomDetailsViewModel
    {
        public string StudentName { get; set; } = string.Empty;
        public string YearLevel { get; set; } = string.Empty;
        public ClassroomCardViewModel Classroom { get; set; } = new();
        public List<ClassAnnouncementViewModel> Announcements { get; set; } = new();
        public List<ClassMaterialViewModel> Materials { get; set; } = new();
        public List<ClassMessageViewModel> Messages { get; set; } = new();
    }

    public class ClassAnnouncementViewModel
    {
        public string AuthorName { get; set; } = string.Empty;
        public string PostTitle { get; set; } = string.Empty;
        public string? PostDescription { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class ClassMaterialViewModel
    {
        public string FileName { get; set; } = string.Empty;
        public string FileSize { get; set; } = string.Empty;
        public string FileType { get; set; } = string.Empty;
        public DateTime UploadedAt { get; set; }
        public string? DownloadUrl { get; set; }
    }

    public class ClassMessageViewModel
    {
        public string AuthorName { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public int CommentCount { get; set; }
    }
}