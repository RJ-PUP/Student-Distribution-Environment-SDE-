using Student_Distribution_Environment.Data;
using Student_Distribution_Environment.Models;

namespace Student_Distribution_Environment.Services;

public class ClassroomFeed(ApplicationDbContext db, ClassroomAccess access, TimeProvider clock)
{
    public IQueryable<FeedItem> ForUser(string userId) =>
        from post in db.Posts
        join subject in db.Subjects on post.SubjectID equals subject.SubjectID
        join classroom in db.Classrooms on subject.ClassID equals classroom.ClassID
        join member in access.ActiveMemberships(userId) on classroom.ClassID equals member.ClassID
        join user in db.Users on member.UserID equals user.Id
        join status in db.PostStatuses.Where(s => s.UserId == userId) on post.PostID equals status.PostID into statuses
        from status in statuses.DefaultIfEmpty()
        let end = post is ClassTask ? (DateTime?)((ClassTask)post).DueAt :
            post is Event ? ((Event)post).EndsAt : ((Announcement)post).UntilAt
        where post.RemovedAt == null
        select new FeedItem
        {
            Post = post, Subject = subject, Classroom = classroom,
            ArchivedAt = status != null && status.IsArchived ? status.ArchivedAt :
                user.AutoArchive && end <= clock.GetUtcNow().UtcDateTime &&
                (status == null || status.RestoredForEnd != end) ? end : null
        };
}
