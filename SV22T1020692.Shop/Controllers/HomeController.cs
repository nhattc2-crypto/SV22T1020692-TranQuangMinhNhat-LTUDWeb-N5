using Microsoft.AspNetCore.Mvc;
using SV22T1020692.Shop.Models;
using System.Diagnostics;

namespace SV22T1020692.Shop.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> logger;

        public HomeController(ILogger<HomeController> log)
        {
            logger = log;
        }

        public IActionResult Index()
        {
            // Trang chủ
            return View();
        }

        public IActionResult Privacy()
        {
            // Trang chính sách
            return View();
        }

        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None, Duration = 0)]
        public IActionResult Error()
        {
            var requestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier;

            var model = new ErrorViewModel
            {
                RequestId = requestId
            };

            return View(model);
        }
    }
}