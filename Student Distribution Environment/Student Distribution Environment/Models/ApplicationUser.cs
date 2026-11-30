using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace Student_Distribution_Environment.Models
{
    public class ApplicationUser : IdentityUser
    {
        private string _studentID;
        private string? _course;
        private string _firstName;
        private string _lastName;
        private string? _middleName;//nullable since optional
        private string _fullName;

        public ApplicationUser(string studentID,
                               string email,
                               string firstName,
                               string lastName,
                               string? course = null,
                               string? middleName = null)
        {
            _studentID = studentID;
            Email = email;
            _course = course;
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
        }
     
        public string StudentID { get { return _studentID; } set { _studentID = value; } }
        public string? Course { get { return _course; } set { _course = value; } }
        public string FirstName { get { return _firstName; } set { _firstName = value; SetFullName(); } }
        public string? MiddleName { get { return _middleName; } set { _middleName = value;  SetFullName(); } }
        public string LastName { get { return _lastName; } set { _lastName = value;  SetFullName(); } }
        public string FullName { get { return _fullName; } }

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