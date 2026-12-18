using Microsoft.EntityFrameworkCore;
using Student_Distribution_Environment.Data;
using Student_Distribution_Environment.Models;

namespace Student_Distribution_Environment.Services;

public class ScheduleService(ApplicationDbContext db, ClassroomAccess access, TimeProvider clock)
{
    public static DateOnly Monday(DateTime now, string zone)
    {
        var today = DateOnly.FromDateTime(ClassroomTime.Local(now, zone));
        return today.AddDays(-((int)today.DayOfWeek + 6) % 7);
    }

    public static IReadOnlyList<Meeting> ForWeek(IEnumerable<WeeklySchedule> plans, DateOnly monday) =>
        plans.FirstOrDefault(s => s.WeekOf == monday)?.Meetings ??
        plans.FirstOrDefault(s => s.WeekOf == null)?.Meetings ?? [];

    public async Task<Subject> CreateSubjectAsync(int classId, string userId, SubjectForm input)
    {
        var subject = new Subject
        {
            ClassID = classId, CreatorId = userId, CreatedAt = clock.GetUtcNow().UtcDateTime,
            SubjectName = input.Name.Trim(), SubjectCode = input.Code.Trim(),
            SubjectDescription = input.Description?.Trim()
        };
        db.Subjects.Add(subject);
        await db.SaveChangesAsync();
        await SaveAsync(subject, null, input.SelectedMeetings());
        return subject;
    }

    // Called inside the classroom transaction. Null restores the usual week.
    public async Task SaveAsync(Subject subject, DateOnly? week, List<Meeting>? meetings)
    {
        var plan = await db.Schedules.Include(s => s.Meetings)
            .SingleOrDefaultAsync(s => s.SubjectID == subject.SubjectID && s.WeekOf == week);
        if (meetings is null || (week is null && meetings.Count == 0))
        {
            if (plan != null) db.Schedules.Remove(plan);
        }
        else
        {
            if (plan == null)
            {
                plan = new WeeklySchedule { SubjectID = subject.SubjectID, WeekOf = week };
                db.Schedules.Add(plan);
            }
            plan.Meetings.Clear();
            await db.SaveChangesAsync();
            plan.Meetings.AddRange(meetings);
        }
        await db.SaveChangesAsync();
        await RefreshAsync(subject);
    }

    private async Task RefreshAsync(Subject subject)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var zone = (await db.Classrooms.FindAsync(subject.ClassID))!.TimeZoneId;
        var monday = Monday(now, zone);
        var next = monday.AddDays(7);
        var plans = await db.Schedules.Include(s => s.Meetings)
            .Where(s => s.SubjectID == subject.SubjectID &&
                (s.WeekOf == null || s.WeekOf == monday || s.WeekOf == next)).ToListAsync();
        var events = await db.Posts.OfType<Event>().Where(e => e.SubjectID == subject.SubjectID &&
            (e.ScheduleWeek == monday || e.ScheduleWeek == next) && e.RemovedAt == null && e.EndsAt > now).ToListAsync();

        foreach (var week in new[] { monday, next })
        {
            foreach (var slot in ForWeek(plans, week))
            {
                var date = week.AddDays(((int)slot.Day + 6) % 7);
                var start = ClassroomTime.Utc(date.ToDateTime(slot.Start), zone);
                var end = ClassroomTime.Utc(date.ToDateTime(slot.End), zone);
                if (start == null || end == null || end <= now) continue;

                var entry = events.SingleOrDefault(e => e.ScheduleWeek == week &&
                    ClassroomTime.Local(e.StartsAt, zone).DayOfWeek == slot.Day);
                if (entry == null)
                {
                    entry = new Event
                    {
                        SubjectID = subject.SubjectID, AuthorId = subject.CreatorId, ScheduleWeek = week,
                        CreatedAt = now, UpdatedAt = now
                    };
                    db.Posts.Add(entry);
                }
                else events.Remove(entry);

                entry.PostTitle = subject.SubjectName + " class";
                entry.PostDescription = subject.SubjectCode + " · " + slot.Day;
                entry.StartsAt = start.Value;
                entry.EndsAt = end;
                entry.Location = slot.Room ?? "";
                if (db.Entry(entry).State == EntityState.Modified) entry.UpdatedAt = now;
            }
        }

        // Only future or ongoing generated meetings can be withdrawn.
        foreach (var obsolete in events) obsolete.RemovedAt = now;
        await db.SaveChangesAsync();
    }

    public async Task RefreshClassesAsync(CancellationToken token)
    {
        var ids = await db.Subjects.Where(s => db.Schedules.Any(plan => plan.SubjectID == s.SubjectID)
            && db.Classrooms.Any(c => c.ClassID == s.ClassID && c.DeletedAt == null))
            .Select(s => s.ClassID).Distinct().ToListAsync(token);
        foreach (var id in ids)
        {
            token.ThrowIfCancellationRequested();
            await using var transaction = await access.LockAsync(id);
            var subjects = await db.Subjects.Where(s => s.ClassID == id &&
                db.Schedules.Any(plan => plan.SubjectID == s.SubjectID)).ToListAsync(token);
            foreach (var subject in subjects) await RefreshAsync(subject);
            await transaction.CommitAsync(token);
            db.ChangeTracker.Clear();
        }
    }
}

public class ScheduleWorker(IServiceScopeFactory scopes, ILogger<ScheduleWorker> logger, TimeProvider clock)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken token)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(15), clock);
        do
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<ScheduleService>().RefreshClassesAsync(token);
            }
            catch (Exception ex) when (!token.IsCancellationRequested)
            {
                logger.LogWarning("Could not refresh class events ({ErrorType}). Check the database migrations.",
                    ex.GetType().Name);
            }
        } while (await timer.WaitForNextTickAsync(token));
    }
}
