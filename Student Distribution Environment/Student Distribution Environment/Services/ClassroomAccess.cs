using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Data.SqlClient;
using Student_Distribution_Environment.Data;
using Student_Distribution_Environment.Models;

namespace Student_Distribution_Environment.Services;

public static class ClassroomRoles
{
    public const string Owner = "Owner";
    public const string Admin = "Admin";
    public const string Beadle = "Beadle";
    public const string Student = "Student";

    public static bool CanManageMembers(string? role) => role is Owner or Admin;
    public static bool IsRepresentative(string? role) => role is Owner or Admin or Beadle;
    public static bool CanManageSubject(string? role, string userId, string creatorId) =>
        CanManageMembers(role) || role == Beadle && userId == creatorId;

    public static bool CanManageMember(string? actor, string? target) =>
        CanManageMembers(actor) && target is Student or Beadle ||
        actor == Owner && target == Admin;
}

public class ClassroomAccess(ApplicationDbContext db)
{
    public IQueryable<ClassroomRow> ClassesFor(string userId) =>
        from member in ActiveMemberships(userId)
        join classroom in db.Classrooms on member.ClassID equals classroom.ClassID
        orderby classroom.ClassName, classroom.ClassID
        select new ClassroomRow(classroom.ClassID, classroom.ClassName, classroom.ClassDescription, member.UserRole);

    public IQueryable<ClassroomMember> ActiveMemberships(string userId) =>
        from member in db.ClassroomMembers
        join classroom in db.Classrooms on member.ClassID equals classroom.ClassID
        where member.UserID == userId && classroom.DeletedAt == null
        select member;

    public IQueryable<Subject> SubjectsFor(string userId) =>
        from subject in db.Subjects
        join member in ActiveMemberships(userId) on subject.ClassID equals member.ClassID
        where !db.SubjectEnrollments.Any(e => e.UserID == userId && e.ClassID == subject.ClassID)
           || db.SubjectEnrollments.Any(e => e.UserID == userId && e.SubjectID == subject.SubjectID)
        select subject;

    public Task<string?> RoleAsync(int classId, string userId) => ActiveMemberships(userId)
        .Where(member => member.ClassID == classId).Select(member => member.UserRole).SingleOrDefaultAsync();

    public async Task<IDbContextTransaction> LockAsync(int classId)
    {
        var transaction = await db.Database.BeginTransactionAsync();
        try
        {
            await db.Database.ExecuteSqlInterpolatedAsync($"""SELECT 1 FROM [Classrooms] WITH (UPDLOCK, HOLDLOCK) WHERE [ClassID] = {classId}""");
            return transaction;
        }
        catch
        {
            await transaction.DisposeAsync();
            throw;
        }
    }

    public static bool ViolatesUniqueIndex(DbUpdateException error, string indexName) =>
        error.GetBaseException() is SqlException sql
        && (sql.Number is 2601 or 2627)
        && sql.Message.Contains(indexName, StringComparison.Ordinal);
}
