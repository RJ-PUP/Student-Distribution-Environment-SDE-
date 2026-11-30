using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography; // para sa randomnumbergenerator

namespace Student_Distribution_Environment.Models
{
    public class Classroom
    {
        private int _classID;
        private string _className;
        private string? _classDescription;//nullable since optional
        private string _joinCode;
        private DateTime _createdAt;
        private const string codeCharacters = "AaBabCcDdEeFfGgHhiJjKkLMmNnoPpQqRrSsTtUuVvWwXxYyZz123456789_!*&%#@";

        public Classroom(string className,
                         string? classDescription = null)
        {
            _classID = 0; // later on dapat yung database mag handle nito,
                         // unique and incremental class id yung magegenerate niya every new class
            _className = className;
            _classDescription = classDescription;
            _joinCode = RandomNumberGenerator.GetString(codeCharacters, 7);
            // database pending feature din i2 kasi later on, kapag nag generate yung program ng code
            // ichecheck ng database yun against sa existing record if unique, kapag hindi, irereject
            // tas mag reregenerate yung program ng keys. di kasi pwedeng incremental/predictable for security
            _createdAt = DateTime.UtcNow;
        }
        [Key]
        public int ClassID { get { return _classID; } private set { _classID = value; } }
        public string ClassName { get { return _className; } set { _className = value; } }
        public string? ClassDescription { get { return _classDescription; } set { _classDescription = value; } }
        public string JoinCode { get { return _joinCode; } private set { _joinCode = value; } }

        public DateTime CreatedAt { get { return _createdAt;  } private set { _createdAt = value;  } }
        public void RegenerateJoinCode()
        {
           _joinCode = RandomNumberGenerator.GetString(codeCharacters, 7);
           // database pending feature din i2 kasi later on, kapag nag generate yung program ng code
           // ichecheck ng database yun against sa existing record if unique, kapag hindi, irereject
           // tas mag reregenerate yung program ng keys. di kasi pwedeng incremental/predictable for security
        }
    }
}
