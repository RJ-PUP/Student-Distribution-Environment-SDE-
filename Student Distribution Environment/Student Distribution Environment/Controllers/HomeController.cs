using Microsoft.AspNetCore.Mvc;
using Student_Distribution_Environment.Models;
using System.Diagnostics;

namespace Student_Distribution_Environment.Controllers
{
    public class HomeController : Controller
    {
        
        public IActionResult Index()
        {
            ApplicationUser Test = new ApplicationUser("2025-07123-MN-0",
            "parulanirvinjohn@gmail.com",
            "Irvin John",
            "Parulan",
            "Javier");

            Console.WriteLine(Test.GetFullName());
            Test.SetFirstName("Princes");
            Test.SetMiddleName("Roldan");
            Console.WriteLine(Test.GetFullName() + "\n" + Test.GetEmail() + "\n" + Test.GetStudentID());

            Classroom Class1 = new Classroom(
                className: "Appdev",
                classDescription : "Subject kay Bato, mah men"
                );
            Console.WriteLine(Class1.GetClassName());
            Class1.SetClassName("Adet ngani");
            Console.WriteLine(Class1.GetClassName() + "\n" + Class1.GetClassDescription() + "\n" + Class1.GetHashCode()
                + "\n" + Class1.GetClassID() + "\n" + Class1.GetJoinCode());
            Class1.SetJoinCode();
            Console.WriteLine(Class1.GetJoinCode());
            return View();
        }

        public IActionResult Privacy()
        {
            return View();
        }
    }
}
