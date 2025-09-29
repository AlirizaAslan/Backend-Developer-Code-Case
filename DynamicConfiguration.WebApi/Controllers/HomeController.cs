using Microsoft.AspNetCore.Mvc;

namespace DynamicConfiguration.WebApi.Controllers
{
    public class HomeController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}