namespace Student_Distribution_Environment.Models
{
    public class ApplicationUser
    {
        private string _studentID;
        private string _email;
        private string _firstName;
        private string _lastName;
        private string? _middleName;//nullable since optional
        private string _fullName;
        private DateTime createdAt;

        public ApplicationUser(string studentID,
                               string email,
                               string firstName,
                               string lastName,
                               string? middleName = null)
        {
            _studentID = studentID;
            _email = email;
            _firstName = firstName;
            _lastName = lastName;
            _middleName = middleName;
            if (string.IsNullOrWhiteSpace(middleName))
            {
                _fullName = firstName + " " + lastName;
            } else
            {
                _fullName = firstName + " " + middleName + " " + lastName;
            }
            createdAt = DateTime.UtcNow;
        }
        public void SetStudentID(string studentID)
        {
            _studentID = studentID;
        }
        public string GetStudentID()
        {
            return _studentID;
        }


        public void SetEmail(string email)
        {
            _email = email;
        }
        public string GetEmail()
        {
            return _email;
        }


        public string GetFirstName()
        {
            return _firstName;
        }
        public void SetFirstName(string firstName)
        {
            _firstName = firstName;
            this.SetFullName();
        }

        public void SetMiddleName(string? middleName)
        {
            _middleName = middleName;
            this.SetFullName();
        }

        public string GetLastName()
        {
            return _lastName;
        }
        public void SetLastName(string lastName)
        {
            _lastName = lastName;
            this.SetFullName();
        }

        public string GetFullName()
        {
            return _fullName;
        }
        private void SetFullName()
        {
            if (string.IsNullOrWhiteSpace(_middleName))
            {
                _fullName = _firstName + " " + _lastName;
            }
            else
            {
                _fullName = _firstName + " " + _middleName + " " + _lastName;
            }
        }
    }
}
