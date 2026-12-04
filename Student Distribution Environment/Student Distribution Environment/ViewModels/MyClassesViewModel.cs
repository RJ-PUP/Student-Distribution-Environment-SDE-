namespace Student_Distribution_Environment.ViewModels
{
    public class MyClassesViewModel
    {
        public string StudentName { get; set; } = string.Empty;
        public string YearLevel { get; set; } = string.Empty;
        public List<ClassroomCardViewModel> Classrooms { get; set; } = new();
    }

    public class ClassroomCardViewModel
    {
        public int ClassID { get; set; }
        public string ClassName { get; set; } = string.Empty;
        public string Course { get; set; } = string.Empty;
        public string YearLevel { get; set; } = string.Empty;
        public string InstructorName { get; set; } = string.Empty;
        public int StudentCount { get; set; }
    }
}