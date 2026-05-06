using Microsoft.AspNetCore.Mvc;

namespace Shop.Controllers
{
    public class CauChuyenController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}