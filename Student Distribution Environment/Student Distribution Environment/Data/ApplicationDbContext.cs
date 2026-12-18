using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Student_Distribution_Environment.Models;

namespace Student_Distribution_Environment.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : IdentityUserContext<ApplicationUser>(options)
{
    public DbSet<Classroom> Classrooms => Set<Classroom>();
    public DbSet<ClassroomMember> ClassroomMembers => Set<ClassroomMember>();
    public DbSet<Subject> Subjects => Set<Subject>();
    public DbSet<WeeklySchedule> Schedules => Set<WeeklySchedule>();
    public DbSet<Post> Posts => Set<Post>();
    public DbSet<PostStatus> PostStatuses => Set<PostStatus>();
    public DbSet<MessageThread> MessageThreads => Set<MessageThread>();
    public DbSet<ClassroomMessage> Messages => Set<ClassroomMessage>();
    public DbSet<Notification> Notifications => Set<Notification>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Classroom>().HasIndex(c => c.JoinCode).IsUnique();
        builder.Entity<Classroom>().Property(c => c.TimeZoneId).HasDefaultValue("Asia/Manila");

        var memberships = builder.Entity<ClassroomMember>();
        memberships.HasKey(member => new { member.UserID, member.ClassID });
        memberships.HasOne<Classroom>().WithMany().HasForeignKey(member => member.ClassID);
        memberships.HasOne<ApplicationUser>().WithMany().HasForeignKey(member => member.UserID).OnDelete(DeleteBehavior.Restrict);
        memberships.HasIndex(member => member.ClassID);
        memberships.HasIndex(member => member.ClassID, "IX_ClassroomMembers_OneOwner")
            .IsUnique().HasFilter(""" [UserRole] = N'Owner' """);
        memberships.ToTable(table => table.HasCheckConstraint("CK_ClassroomMembers_AllowedRole",
            """ [UserRole] IN (N'Owner', N'Admin', N'Beadle', N'Student') """));

        var subjects = builder.Entity<Subject>();
        subjects.HasOne<Classroom>().WithMany().HasForeignKey(subject => subject.ClassID).OnDelete(DeleteBehavior.Restrict);
        subjects.HasOne<ApplicationUser>().WithMany().HasForeignKey(subject => subject.CreatorId).OnDelete(DeleteBehavior.Restrict);

        builder.Entity<ApplicationUser>().Property(u => u.AutoArchive).HasDefaultValue(true).HasSentinel(true);
        var schedules = builder.Entity<WeeklySchedule>();
        schedules.HasIndex(s => new { s.SubjectID, s.WeekOf }).IsUnique().HasFilter(null);
        schedules.HasOne<Subject>().WithMany().HasForeignKey(s => s.SubjectID);
        schedules.HasMany(s => s.Meetings).WithOne().HasForeignKey("ScheduleId").IsRequired();
        builder.Entity<Meeting>().HasIndex("ScheduleId", "Day").IsUnique();

        var posts = builder.Entity<Post>();
        posts.Ignore(post => post.Kind);
        posts.HasDiscriminator<string>("PostType")
            .HasValue<Announcement>("Announcement").HasValue<ClassTask>("Task").HasValue<Event>("Event");
        posts.HasOne<Subject>().WithMany().HasForeignKey(post => post.SubjectID).OnDelete(DeleteBehavior.Restrict);
        posts.HasOne<ApplicationUser>().WithMany().HasForeignKey(post => post.AuthorId).OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Event>().HasIndex(e => new { e.SubjectID, e.ScheduleWeek, e.StartsAt })
            .IsUnique().HasFilter("[ScheduleWeek] IS NOT NULL AND [RemovedAt] IS NULL");

        var statuses = builder.Entity<PostStatus>();
        statuses.HasKey(status => new { status.UserId, status.PostID });
        statuses.HasOne<ApplicationUser>().WithMany().HasForeignKey(status => status.UserId).OnDelete(DeleteBehavior.Restrict);
        statuses.HasOne<Post>().WithMany().HasForeignKey(status => status.PostID).OnDelete(DeleteBehavior.Restrict);
        statuses.ToTable(table => table.HasCheckConstraint("CK_PostStatuses_ArchiveTime",
            """ [IsArchived] = CASE WHEN [ArchivedAt] IS NULL THEN CONVERT(bit, 0) ELSE CONVERT(bit, 1) END """));

        var threads = builder.Entity<MessageThread>();
        threads.HasOne<Classroom>().WithMany().HasForeignKey(thread => thread.ClassId).OnDelete(DeleteBehavior.Restrict);
        threads.HasOne<ApplicationUser>().WithMany().HasForeignKey(thread => thread.SenderId).OnDelete(DeleteBehavior.Restrict);
        threads.HasOne<ApplicationUser>().WithMany().HasForeignKey(thread => thread.RepresentativeId).OnDelete(DeleteBehavior.Restrict);
        threads.ToTable(table => table.HasCheckConstraint("CK_MessageThreads_DifferentParticipants",
            """ [SenderId] <> [RepresentativeId] """));
        builder.Entity<ClassroomMessage>().HasOne<MessageThread>().WithMany().HasForeignKey(message => message.ThreadId)
            .OnDelete(DeleteBehavior.Restrict);

        var notifications = builder.Entity<Notification>();
        notifications.HasOne<ApplicationUser>().WithMany().HasForeignKey(notice => notice.RecipientId).OnDelete(DeleteBehavior.Restrict);
        notifications.HasOne<Classroom>().WithMany().HasForeignKey(notice => notice.ClassId).OnDelete(DeleteBehavior.Restrict);
        notifications.HasOne<Post>().WithMany().HasForeignKey(notice => notice.PostId).OnDelete(DeleteBehavior.Restrict);
        notifications.HasOne<MessageThread>().WithMany().HasForeignKey(notice => notice.ThreadId).OnDelete(DeleteBehavior.Restrict);
        notifications.HasIndex(notice => new { notice.RecipientId, notice.PostId, notice.Summary, notice.ReminderSlot }, "IX_Notifications_ReminderSlot")
            .IsUnique().HasFilter(""" [ReminderSlot] IS NOT NULL """);
        notifications.ToTable(table => table.HasCheckConstraint("CK_Notifications_Destination",
            """ (([PostId] IS NULL AND [ThreadId] IS NOT NULL) OR ([PostId] IS NOT NULL AND [ThreadId] IS NULL)) AND ([ReminderSlot] IS NULL OR [PostId] IS NOT NULL) """));
    }
}
