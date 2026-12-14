using System.ComponentModel.DataAnnotations;

namespace Student_Distribution_Environment.Models
{
    public class ClassroomMember
    {
        private string _userID;
        private int _classID;
        private string _userRole;
        private DateTime _joinedAt;

        public ClassroomMember(string userID, int classID, string userRole)
        {
            _userID = userID;
            _classID = classID;
            _userRole = userRole;
            _joinedAt = DateTime.UtcNow;
        }

        [Required]
        public string UserID {  get { return _userID; } private set { _userID = value; } }

        public int ClassID { get { return _classID; }  private set { _classID = value; } }

        [Required, AllowedValues("Owner", "Admin", "Beadle", "Student"), Display(Name = "Classroom role")]
        public string UserRole { get { return _userRole; }  set { _userRole = value; } }
        public DateTime JoinedAt { get { return _joinedAt; } private set { _joinedAt = value; } }

    }
}
