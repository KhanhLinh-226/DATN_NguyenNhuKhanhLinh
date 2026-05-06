using Microsoft.AspNetCore.Mvc;

namespace Shop.Controllers
{
    public class HuongDanController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}