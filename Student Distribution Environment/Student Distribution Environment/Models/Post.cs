namespace Student_Distribution_Environment.Models
{
    public abstract class Post
    {
        private int _postID;
        private int _subjectID;
        private string _postTitle;
        private string? _postDescription;
        private DateTime _createdAt;

        protected Post(int postID,
                   int subjectID,
                   string postTitle,
                   string? postDescription = null)
        {
            _postID = postID;
            _subjectID = subjectID;
            _postTitle = postTitle;
            _postDescription = postDescription;
            _createdAt = DateTime.UtcNow;
        }
        
        public string PostTitle { get { return _postTitle; } set { _postTitle = value; } }
        public string? PostDescripttion { get { return _postDescription; } set { _postDescription = value; }  }
        public DateTime CreatedAt { get { return _createdAt; } }
    }

    public class Announcement : Post
    {
        public Announcement(int postID,
                            int subjectID,
                            string postTitle,
                            string? postDescription = null)
            : base(postID, subjectID, postTitle, postDescription) { }
    }

    public class Task : Post
    {
        private DateTime _dueAt;
        public Task(DateTime dueAt,
                     int postID,
                     int subjectID,
                     string postTitle,
                     string? postDescription = null)
            : base(postID, subjectID, postTitle, postDescription)
        {
            _dueAt = dueAt;
        }

        public DateTime DueAt { get { return _dueAt; }  set { _dueAt = value; } }
    }

    public class Event : Post
    {
        private DateTime _startsAt;
        private DateTime? _endsAt;
        private string _location; 

        public Event(DateTime startsAt,
                     string location,
                     int postID,
                     int subjectID,
                     string postTitle,
                     DateTime? endsAt = null,
                     string? postDescription = null) 
            : base(postID, subjectID, postTitle, postDescription)
        {
            _startsAt = startsAt;
            _endsAt = endsAt;
            _location = location;
        }
        public DateTime StartsAt { get { return _startsAt; } set { _startsAt = value; }  }
        public DateTime? EndsAt {  get { return _endsAt; } set  {  _endsAt = value; }  }
    }

}
       
        

   