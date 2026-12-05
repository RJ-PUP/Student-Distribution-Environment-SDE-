using Microsoft.AspNetCore.Mvc;
using Student_Distribution_Environment.ViewModels;

namespace Student_Distribution_Environment.Controllers
{
    public class MessagesController : Controller
    {
        public IActionResult Index(string filter = "All", string? selectedConversationID = null)
        {
            var conversations = GetConversations();

            filter = filter switch
            {
                "Professors" => "Professors",
                "Members" => "Members",
                _ => "All"
            };

            var filteredConversations = filter switch
            {
                "Professors" => conversations
                    .Where(c => c.Role == "Professor")
                    .ToList(),

                "Members" => conversations
                    .Where(c => c.Role == "Member")
                    .ToList(),

                _ => conversations
            };

            filteredConversations = filteredConversations
                .OrderByDescending(c => c.LastMessageAt)
                .ToList();

            var selectedConversation = filteredConversations
                .FirstOrDefault(c => c.ConversationID == selectedConversationID)
                ?? filteredConversations.FirstOrDefault();

            var model = new MessagesViewModel
            {
                StudentName = "Jomar Gonzales",
                YearLevel = "2nd Year",
                CurrentUserID = "current-user",
                SelectedFilter = filter,
                SelectedConversationID = selectedConversation?.ConversationID,
                Conversations = filteredConversations
            };

            return View(model);
        }

        private List<MessageConversationViewModel> GetConversations()
        {
            var today = DateTime.Today;

            return new List<MessageConversationViewModel>
            {
                new MessageConversationViewModel
                {
                    ConversationID = "prof-1",
                    FullName = "Prof. Bato",
                    Role = "Professor",
                    CourseSection = "APPDEV",
                    LastMessage = "Sure! See you tomorrow!",
                    LastMessageAt = today.AddHours(14).AddMinutes(42),
                    IsOnline = true,
                    UnreadCount = 2,
                    Messages = new()
                    {
                        new MessageChatViewModel
                        {
                            SenderID = "prof-1",
                            SenderName = "Prof. Bato",
                            Message = "Good afternoon! Please review the updated guidelines for the project.",
                            SentAt = today.AddHours(14).AddMinutes(30)
                        },
                        new MessageChatViewModel
                        {
                            SenderID = "current-user",
                            SenderName = "Jomar Gonzales",
                            Message = "Noted po, sir. Thank you!",
                            SentAt = today.AddHours(14).AddMinutes(35),
                            IsOwnMessage = true
                        },
                        new MessageChatViewModel
                        {
                            SenderID = "prof-1",
                            SenderName = "Prof. Bato",
                            Message = "Sure! See you tomorrow!",
                            SentAt = today.AddHours(14).AddMinutes(42)
                        }
                    }
                },

                new MessageConversationViewModel
                {
                    ConversationID = "group-1",
                    FullName = "BSCS 2-1N",
                    Role = "Group",
                    CourseSection = "BSCS 2-1N",
                    LastMessage = "Mae: Can you send me the files?",
                    LastMessageAt = today.AddHours(13).AddMinutes(30),
                    IsGroup = true,
                    UnreadCount = 1,
                    Messages = new()
                    {
                        new MessageChatViewModel
                        {
                            SenderID = "member-5",
                            SenderName = "Mae",
                            Message = "Can you send me the files?",
                            SentAt = today.AddHours(13).AddMinutes(30)
                        }
                    }
                },

                CreateConversation(
                    "member-1", "Jomar Gonzales", "Member",
                    "BSCS 2-1N", "I give up!",
                    today.AddHours(12).AddMinutes(30), true),

                CreateConversation(
                    "member-2", "Andrea Brillantes", "Member",
                    "BSCS 2-1N", "Wazzup!",
                    today.AddDays(-1).AddHours(15), true),

                CreateConversation(
                    "member-3", "Rhea Mae Cagil", "Member",
                    "BSCS 2-1N", "Alright, got it!",
                    today.AddDays(-3).AddHours(10)),

                CreateConversation(
                    "member-4", "Adelaine Entac", "Member",
                    "BSCS 2-1N", "Sure!",
                    today.AddDays(-4).AddHours(11)),

                CreateConversation(
                    "prof-2", "Prof. Dela Cruz", "Professor",
                    "Data Structures", "Can you please send me the files?",
                    today.AddHours(13).AddMinutes(20), true, 1),

                CreateConversation(
                    "prof-3", "Prof. Dimaculangan", "Professor",
                    "Computer Science", "Thank you sir!",
                    today.AddHours(12).AddMinutes(20)),

                CreateConversation(
                    "prof-4", "Prof. Reyes", "Professor",
                    "Computer Science", "Hello Ma'am, good evening!",
                    today.AddDays(-1).AddHours(18)),

                CreateConversation(
                    "prof-5", "Prof. Santos", "Professor",
                    "Data Structures", "Alright, I got it dear.",
                    today.AddDays(-3).AddHours(14)),

                CreateConversation(
                    "prof-6", "Prof. Garcia", "Professor",
                    "Computer Science", "Please remind the class.",
                    today.AddDays(-4).AddHours(9)),

                new MessageConversationViewModel
                {
                    ConversationID = "member-6",
                    FullName = "Gina Lopez",
                    Role = "Member",
                    CourseSection = "BSCS 2-1N",
                    LastMessage = "Waiting for sir's reply.",
                    LastMessageAt = today.AddHours(14).AddMinutes(40),
                    IsOnline = true,
                    UnreadCount = 2,
                    Messages = new()
                    {
                        new MessageChatViewModel
                        {
                            SenderID = "member-6",
                            SenderName = "Gina Lopez",
                            Message = "Oh, hey! Good afternoon! Sir already posted the assignments.",
                            SentAt = today.AddHours(14).AddMinutes(30)
                        },
                        new MessageChatViewModel
                        {
                            SenderID = "current-user",
                            SenderName = "Jomar Gonzales",
                            Message = "Hi, may I know when is the deadline please?",
                            SentAt = today.AddHours(14).AddMinutes(35),
                            IsOwnMessage = true
                        },
                        new MessageChatViewModel
                        {
                            SenderID = "member-6",
                            SenderName = "Gina Lopez",
                            Message = "Waiting for sir's reply.",
                            SentAt = today.AddHours(14).AddMinutes(40)
                        }
                    }
                },

                CreateConversation(
                    "member-7", "Maria Mercedes", "Member",
                    "BSCS 2-1N", "I'll just say it tomorrow hehe.",
                    today.AddHours(13).AddMinutes(25), true, 1)
            };
        }

        private MessageConversationViewModel CreateConversation(
            string id,
            string fullName,
            string role,
            string courseSection,
            string lastMessage,
            DateTime lastMessageAt,
            bool isOnline = false,
            int unreadCount = 0)
        {
            return new MessageConversationViewModel
            {
                ConversationID = id,
                FullName = fullName,
                Role = role,
                CourseSection = courseSection,
                LastMessage = lastMessage,
                LastMessageAt = lastMessageAt,
                IsOnline = isOnline,
                UnreadCount = unreadCount,
                Messages = new()
                {
                    new MessageChatViewModel
                    {
                        SenderID = id,
                        SenderName = fullName,
                        Message = lastMessage,
                        SentAt = lastMessageAt
                    }
                }
            };
        }
    }
}