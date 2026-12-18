using Microsoft.EntityFrameworkCore;
using Student_Distribution_Environment.Data;
using Student_Distribution_Environment.Models;

namespace Student_Distribution_Environment.Services;

public class ReminderService(ApplicationDbContext db, ClassroomAccess access, TimeProvider clock)
{
    public async Task<int> CheckAsync(DateTimeOffset? checkTime = null, CancellationToken cancellationToken = default)
    {
        var now = (checkTime ?? clock.GetUtcNow()).UtcDateTime;
        var classes = await db.Classrooms.Where(classroom => classroom.DeletedAt == null)
            .Select(classroom => classroom.ClassID).ToListAsync(cancellationToken);
        var count = 0;

        foreach (var id in classes)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await using var transaction = await access.LockAsync(id);
            var classroom = await db.Classrooms.AsNoTracking().SingleOrDefaultAsync(
                entry => entry.ClassID == id && entry.DeletedAt == null, cancellationToken);
            if (classroom is null)
                continue;

            var dueCandidates = await (
                from task in db.Posts.OfType<ClassTask>()
                join subject in db.Subjects on task.SubjectID equals subject.SubjectID
                where subject.ClassID == id && task.RemovedAt == null && task.DueAt < now.AddDays(2)
                select new { task.PostID, task.DueAt }).ToListAsync(cancellationToken);
            var zone = classroom.TimeZoneId;
            var slot = DateOnly.FromDateTime(ClassroomTime.Local(now, zone));
            var recipients = await (from member in db.ClassroomMembers
                join user in db.Users on member.UserID equals user.Id
                where member.ClassID == id
                select new { user.Id, user.AutoArchive }).ToListAsync(cancellationToken);
            var statuses = await (
                from status in db.PostStatuses
                join task in db.Posts.OfType<ClassTask>() on status.PostID equals task.PostID
                join subject in db.Subjects on task.SubjectID equals subject.SubjectID
                where subject.ClassID == id
                select status).ToDictionaryAsync(s => (s.UserId, s.PostID), cancellationToken);
            var sent = (await db.Notifications.Where(item => item.ClassId == id && item.ReminderSlot == slot)
                .Select(item => new { item.RecipientId, item.PostId, item.Summary }).ToListAsync(cancellationToken))
                .Select(item => (item.RecipientId, item.PostId, item.Summary)).ToHashSet();

            foreach (var task in dueCandidates)
            {
                var kind = ClassroomTime.ReminderKind(task.DueAt, now, zone);
                if (kind is null)
                    continue;

                foreach (var recipient in recipients)
                {
                    statuses.TryGetValue((recipient.Id, task.PostID), out var status);
                    if (status?.IsArchived == true || sent.Contains((recipient.Id, task.PostID, kind))
                        || recipient.AutoArchive && task.DueAt <= now && status?.RestoredForEnd != task.DueAt)
                        continue;

                    var notice = Notification.ForPost(recipient.Id, id, task.PostID, kind, now);
                    notice.ReminderSlot = slot;
                    db.Notifications.Add(notice);
                    count++;
                }
            }

            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            db.ChangeTracker.Clear();
        }

        return count;
    }
}

public class ReminderWorker(IServiceScopeFactory scopes, ILogger<ReminderWorker> logger, TimeProvider clock) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(5), clock);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<ReminderService>().CheckAsync(cancellationToken: stoppingToken);
            }
            catch (Exception error) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogWarning("The reminder check could not finish ({ErrorType}). It will retry next interval.",
                    error.GetType().Name);
            }
        }
    }
}
