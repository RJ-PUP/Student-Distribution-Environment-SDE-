using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;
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

    public Task<string?> RoleAsync(int classId, string userId) => ActiveMemberships(userId)
        .Where(member => member.ClassID == classId).Select(member => member.UserRole).SingleOrDefaultAsync();

    public async Task<IDbContextTransaction> LockAsync(int classId)
    {
        var transaction = await db.Database.BeginTransactionAsync();
        try
        {
            await db.Database.ExecuteSqlInterpolatedAsync($"""SELECT 1 FROM "Classrooms" WHERE "ClassID" = {classId} FOR UPDATE""");
            return transaction;
        }
        catch
        {
            await transaction.DisposeAsync();
            throw;
        }
    }

    public static bool ViolatesUniqueIndex(DbUpdateException error, string indexName) =>
        error.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } postgres
        && postgres.ConstraintName == indexName;
}
