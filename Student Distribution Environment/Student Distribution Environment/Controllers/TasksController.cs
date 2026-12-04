using Microsoft.AspNetCore.Mvc;

namespace Student_Distribution_Environment.Controllers
{
    public class TasksController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
