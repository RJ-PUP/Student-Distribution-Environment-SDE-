using Student_Distribution_Environment.Data;
using Student_Distribution_Environment.Models;

namespace Student_Distribution_Environment.Services;

public class MessageAccess(ApplicationDbContext db, ClassroomAccess classroomAccess)
{
    public IQueryable<MessageThread> VisibleTo(string accountId) =>
        from thread in db.MessageThreads
        join ownMember in classroomAccess.ActiveMemberships(accountId) on thread.ClassId equals ownMember.ClassID
        where (thread.SenderId == accountId || thread.RepresentativeId == accountId)
            && db.ClassroomMembers.Any(member => member.ClassID == thread.ClassId && member.UserID == thread.SenderId)
            && db.ClassroomMembers.Any(member => member.ClassID == thread.ClassId && member.UserID == thread.RepresentativeId
                && (member.UserRole == ClassroomRoles.Owner || member.UserRole == ClassroomRoles.Admin || member.UserRole == ClassroomRoles.Beadle))
        select thread;
}
