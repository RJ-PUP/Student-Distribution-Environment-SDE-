using Student_Distribution_Environment.Data;
using Student_Distribution_Environment.Models;

namespace Student_Distribution_Environment.Services;

public class ClassroomFeed(ApplicationDbContext db, ClassroomAccess access)
{
    public IQueryable<FeedItem> ForUser(string userId) =>
        from post in db.Posts
        join subject in db.Subjects on post.SubjectID equals subject.SubjectID
        join classroom in db.Classrooms on subject.ClassID equals classroom.ClassID
        join member in access.ActiveMemberships(userId) on classroom.ClassID equals member.ClassID
        join status in db.PostStatuses.Where(s => s.UserId == userId) on post.PostID equals status.PostID into statuses
        from status in statuses.DefaultIfEmpty()
        where post.RemovedAt == null
        select new FeedItem
        {
            Post = post, Subject = subject, Classroom = classroom,
            ArchivedAt = status == null ? null : status.ArchivedAt
        };
}
