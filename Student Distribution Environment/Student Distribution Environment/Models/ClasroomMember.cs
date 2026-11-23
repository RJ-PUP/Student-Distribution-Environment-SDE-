namespace Student_Distribution_Environment.Models
{
    public class ClassroomMember
    {
        private string _studentID;
        private int _classID;
        private string _userRole;
        private DateTime _joinedAt;

        public ClassroomMember(string studentID, int classID, string userRole)
        {
            _studentID = studentID;
            _classID = classID;
            _userRole = userRole;
            _joinedAt = DateTime.UtcNow;
        }

        public string GetUserRole()
        {
            return _userRole;
        }
        public void SetUserRole(string userRole)
        {
            _userRole = userRole;
        }
    }
}
