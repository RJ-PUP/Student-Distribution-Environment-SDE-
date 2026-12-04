namespace Student_Distribution_Environment.ViewModels
{
    public class ClassroomMessagesViewModel
    {
        public ClassroomCardViewModel Classroom { get; set; } = new();
        public List<ClassConversationViewModel> Conversations { get; set; } = new();
        public string? SelectedUserID { get; set; }
    }

    public class ClassConversationViewModel
    {
        public string UserID { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public string CourseSection { get; set; } = string.Empty;
        public string? ProfileImageUrl { get; set; }
        public string LastMessage { get; set; } = string.Empty;
        public DateTime LastMessageAt { get; set; }
        public bool IsOnline { get; set; }
        public int UnreadCount { get; set; }
        public List<ClassChatMessageViewModel> Messages { get; set; } = new();
    }

    public class ClassChatMessageViewModel
    {
        public string SenderID { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public DateTime SentAt { get; set; }
        public bool IsOwnMessage { get; set; }
    }
}