namespace Student_Distribution_Environment.ViewModels
{
    public class MessagesViewModel
    {
        public string StudentName { get; set; } = string.Empty;
        public string YearLevel { get; set; } = string.Empty;
        public string CurrentUserID { get; set; } = string.Empty;
        public string SelectedFilter { get; set; } = "All";
        public string? SelectedConversationID { get; set; }
        public List<MessageConversationViewModel> Conversations { get; set; } = new();
    }

    public class MessageConversationViewModel
    {
        public string ConversationID { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public string CourseSection { get; set; } = string.Empty;
        public string? ProfileImageUrl { get; set; }
        public string LastMessage { get; set; } = string.Empty;
        public DateTime LastMessageAt { get; set; }
        public bool IsOnline { get; set; }
        public bool IsGroup { get; set; }
        public int UnreadCount { get; set; }
        public List<MessageChatViewModel> Messages { get; set; } = new();
    }

    public class MessageChatViewModel
    {
        public string SenderID { get; set; } = string.Empty;
        public string SenderName { get; set; } = string.Empty;
        public string? ProfileImageUrl { get; set; }
        public string Message { get; set; } = string.Empty;
        public DateTime SentAt { get; set; }
        public bool IsOwnMessage { get; set; }
    }
}