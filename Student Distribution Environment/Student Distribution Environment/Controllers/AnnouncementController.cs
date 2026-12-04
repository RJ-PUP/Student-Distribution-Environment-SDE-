using Microsoft.AspNetCore.Mvc;

namespace Student_Distribution_Environment.Controllers
{
    public class AnnouncementController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
