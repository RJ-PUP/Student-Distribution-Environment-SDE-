namespace Student_Distribution_Environment.Models
{
    public class Subject
    {
        private int _subjectID;
        private int _classID;
        private string _subjectName;
        private string _subjectCode; 
        private string? _subjectDescription; //nullable since optional
        private DateTime _createdAt; 
        
        public Subject(int classID,
                       string subjectName,
                       string subjectCode,
                       string? subjectDescription = null)
        {
            _subjectID = 0;// later on dapat yung database mag handle nito,
                               // unique and incremental class id yung magegenerate niya every new class
            _classID = classID;
            _subjectName = subjectName;
            _subjectCode = subjectCode;
            _subjectDescription = subjectDescription;
            _createdAt = DateTime.UtcNow;
        }

        public string GetSubjectName() 
        {
            return _subjectName;
        }
        public void SetSubjectName(string subjectName)
        {
            _subjectName = subjectName;
        }

        public string GetSubjectCode()
        {
            return _subjectCode;
        }
        public void SetSubjectCode(string subjectCode)
        {
            _subjectCode = subjectCode;
        }

        public string GetSubjectDescription()
        {
            return _subjectDescription;
        }
        public void SetSubjectDescription(string? subjectDescription)
        {
            _subjectDescription = subjectDescription;
        }

    }
}
