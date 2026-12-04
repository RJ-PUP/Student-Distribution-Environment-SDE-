using Microsoft.AspNetCore.Mvc;
using Student_Distribution_Environment.ViewModels;

namespace Student_Distribution_Environment.Controllers
{
    public class MyClassesController : Controller
    {
        private List<ClassroomCardViewModel> GetClassrooms()
        {
            return new List<ClassroomCardViewModel>
            {
                new ClassroomCardViewModel
                {
                    ClassID = 1,
                    ClassName = "Application Development",
                    Course = "BSCS",
                    YearLevel = "2nd Year",
                    InstructorName = "Prof. Bato",
                    StudentCount = 35
                },
                new ClassroomCardViewModel
                {
                    ClassID = 2,
                    ClassName = "Data Structures",
                    Course = "BSCS",
                    YearLevel = "2nd Year",
                    InstructorName = "Prof. Santos",
                    StudentCount = 40
                }
            };
        }

        public IActionResult Index()
        {
            var model = new MyClassesViewModel
            {
                StudentName = "Jomar Gonzales",
                YearLevel = "2nd Year",
                Classrooms = GetClassrooms()
            };

            return View(model);
        }

        public IActionResult Details(int id, bool showMembers = false, bool showMessages = false, string? selectedUserID = null)
        {
            var classroom = GetClassrooms()
                .FirstOrDefault(c => c.ClassID == id);

            if (classroom == null)
            {
                return NotFound();
            }

            var model = new ClassroomDetailsViewModel
            {
                StudentName = "Jomar Gonzales",
                YearLevel = "2nd Year",
                Classroom = classroom
            };

            if (id == 1)
            {
                model.Announcements = new()
                {
                    new ClassAnnouncementViewModel
                    {
                        AuthorName = classroom.InstructorName,
                        PostTitle = "Welcome to Application Development",
                        PostDescription = "Make sure to check Material Section for first discussion.",
                        CreatedAt = DateTime.Today.AddHours(9).AddMinutes(30)
                    },
                    new ClassAnnouncementViewModel
                    {
                        AuthorName = classroom.InstructorName,
                        PostTitle = "Uploaded Class Materials",
                        PostDescription = "Lecture slides are now available.",
                        CreatedAt = DateTime.Today.AddDays(-1).AddHours(21).AddMinutes(30)
                    },
                    new ClassAnnouncementViewModel
                    {
                        AuthorName = classroom.InstructorName,
                        PostTitle = "Upcoming Midterm Exam",
                        PostDescription = "Please prepare for the upcoming exam.",
                        CreatedAt = DateTime.Today.AddDays(-1).AddHours(16).AddMinutes(30)
                    }
                };

                model.Materials = new()
                {
                    new ClassMaterialViewModel
                    {
                        FileName = "Lesson 1 - Introduction.pdf",
                        FileSize = "2.4 MB",
                        FileType = "PDF",
                        UploadedAt = new DateTime(2026, 11, 14)
                    },
                    new ClassMaterialViewModel
                    {
                        FileName = "Programming Notes.docx",
                        FileSize = "1.2 MB",
                        FileType = "DOCX",
                        UploadedAt = new DateTime(2026, 11, 12)
                    },
                    new ClassMaterialViewModel
                    {
                        FileName = "Reviewer-Midterms.docx",
                        FileSize = "2.2 MB",
                        FileType = "DOCX",
                        UploadedAt = new DateTime(2026, 11, 9)
                    }
                };

                model.Messages = new()
                {
                    new ClassMessageViewModel
                    {
                        AuthorName = "Eugene Bato",
                        Message = "Will the quiz be online or F2F?",
                        CreatedAt = DateTime.Today.AddDays(-1).AddHours(16).AddMinutes(12),
                        CommentCount = 3
                    }
                };
            }

            if (showMessages)
            {
                ViewData["MessagesModel"] = GetMessagesModel(classroom, selectedUserID);
            }
            else if (showMembers)
            {
                ViewData["MembersModel"] = GetMembersModel(classroom);
            }

            return View(model);
        }

        private ClassroomMembersViewModel GetMembersModel(ClassroomCardViewModel classroom)
        {
            var model = new ClassroomMembersViewModel
            {
                StudentName = "Jomar Gonzales",
                YearLevel = "2nd Year",
                Classroom = classroom
            };

            if (classroom.ClassID == 1)
            {
                model.Members = new()
                {
                    new ClassroomMemberViewModel
                    {
                        UserID = "demo-1",
                        FullName = "Mr. Eugene Bato",
                        Role = "Professor",
                        CourseSection = "Computer Science",
                        JoinedAt = new DateTime(2026, 11, 1)
                    },
                    new ClassroomMemberViewModel
                    {
                        UserID = "demo-2",
                        FullName = "Jomar Gonzales",
                        Role = "Student",
                        CourseSection = "BSCS 2-1N",
                        JoinedAt = new DateTime(2026, 11, 2)
                    },
                    new ClassroomMemberViewModel
                    {
                        UserID = "demo-3",
                        FullName = "Stephen Gumba",
                        Role = "Student",
                        CourseSection = "BSCS 2-1N",
                        JoinedAt = new DateTime(2026, 11, 2)
                    }
                };
            }

            return model;
        }

        public IActionResult Members(int id)
        {
            return RedirectToAction(nameof(Details), new { id, showMembers = true });
        }

        private ClassroomMessagesViewModel GetMessagesModel(ClassroomCardViewModel classroom, string? selectedUserID)
        {
            var model = new ClassroomMessagesViewModel
            {
                Classroom = classroom
            };

            if (classroom.ClassID == 1)
            {
                model.Conversations = new()
                {
                    new ClassConversationViewModel
                    {
                        UserID = "demo-1",
                        FullName = "Eugene Bato",
                        Role = "App Dev Professor",
                        CourseSection = "BSCS 1-5",
                        LastMessage = "We will meet on Thursday.",
                        LastMessageAt = DateTime.Today.AddHours(15).AddMinutes(29),
                        IsOnline = true,
                        UnreadCount = 1,
                        Messages = new()
                        {
                            new ClassChatMessageViewModel
                            {
                                SenderID = "demo-1",
                                Message = "Please announce this to the class.",
                                SentAt = DateTime.Today.AddHours(8).AddMinutes(27),
                                IsOwnMessage = false
                            },
                            new ClassChatMessageViewModel
                            {
                                SenderID = "demo-current",
                                Message = "Hello Sir, do we have F2F today?",
                                SentAt = DateTime.Today.AddHours(13).AddMinutes(30),
                                IsOwnMessage = true
                            },
                            new ClassChatMessageViewModel
                            {
                                SenderID = "demo-1",
                                Message = "We will meet on next Thursday.",
                                SentAt = DateTime.Today.AddHours(15).AddMinutes(29),
                                IsOwnMessage = false
                            }
                        }
                    },
                    new ClassConversationViewModel
                    {
                        UserID = "demo-2",
                        FullName = "Jomar Gonzales",
                        Role = "Student",
                        CourseSection = "BSCS 2-1N",
                        LastMessage = "Noted! Please fix it asap.",
                        LastMessageAt = DateTime.Today.AddHours(14),
                        IsOnline = true,
                        Messages = new()
                        {
                            new ClassChatMessageViewModel
                            {
                                SenderID = "demo-2",
                                Message = "Noted! Please fix it asap.",
                                SentAt = DateTime.Today.AddHours(14),
                                IsOwnMessage = false
                            }
                        }
                    },
                    new ClassConversationViewModel
                    {
                        UserID = "demo-4",
                        FullName = "Maria Lumabo",
                        Role = "Student",
                        CourseSection = "BSCS 2-1N",
                        LastMessage = "Huey, Babad na babad nako here",
                        LastMessageAt = DateTime.Today.AddHours(13),
                        IsOnline = true,
                        Messages = new()
                        {
                            new ClassChatMessageViewModel
                            {
                                SenderID = "demo-4",
                                Message = "Huey, Babad na babad nako here",
                                SentAt = DateTime.Today.AddHours(13),
                                IsOwnMessage = false
                            }
                        }
                    },
                    new ClassConversationViewModel
                    {
                        UserID = "demo-5",
                        FullName = "Cathy Fukiko",
                        Role = "Student",
                        CourseSection = "BSCS 2-1N",
                        LastMessage = "This is so over na my ghad!",
                        LastMessageAt = DateTime.Today.AddHours(12),
                        IsOnline = true,
                        Messages = new()
                        {
                            new ClassChatMessageViewModel
                            {
                                SenderID = "demo-5",
                                Message = "This is so over na my ghad!",
                                SentAt = DateTime.Today.AddHours(12),
                                IsOwnMessage = false
                            }
                        }
                    }
                };
            }

            model.SelectedUserID = model.Conversations
                .FirstOrDefault(c => c.UserID == selectedUserID)?.UserID
                ?? model.Conversations.FirstOrDefault()?.UserID;

            return model;
        }

        public IActionResult Messages(int id, string? selectedUserID = null)
        {
            return RedirectToAction(nameof(Details), new
            {
                id,
                showMessages = true,
                selectedUserID
            });
        }
    }
}