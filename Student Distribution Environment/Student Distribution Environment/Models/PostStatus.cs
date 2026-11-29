namespace Student_Distribution_Environment.Models
{
    public class PostStatus
    {
        private string _studentID;
        private int _postID;
        private bool _isArchived;
        private DateTime? _archiveTime;

        public PostStatus(string studentID, int postID)
        {
            _studentID = studentID;
            _postID = postID;
            _isArchived = false;
            _archiveTime = null;
        }

        public bool GetPostStatus()
        {
            return _isArchived;
        }
        public void SetPostStatus(bool isArchived)
        {
            _isArchived = isArchived;
            if (isArchived == true)
            {
                _archiveTime = DateTime.UtcNow;
            }
            else
            {
                _archiveTime = null;
            }
        }
        public bool IsArchived {  get { return _isArchived; } set { _isArchived = value;
                if (value == true) { _archiveTime = DateTime.UtcNow; }
                else { _archiveTime = null; }}
        }
    }
}
