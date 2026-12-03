using System.Diagnostics;
using AdminXLoginRegistration.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LibraryManagementSystem.Areas.AdminArea.Controllers
{
    [Area("AdminArea")] 
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;

        public HomeController(ILogger<HomeController> logger)
        {
            _logger = logger;
        }

        [Authorize]
        public IActionResult Index()
        {
            if (User.IsInRole("Admin"))
            {
                return RedirectToAction("Dashboard", "Admin", new { area = "AdminArea" });
            }
            if (User.IsInRole("Customer"))
            {
                return RedirectToAction("Index", "Customer", new { area = "CustomerArea" });
            }

            return RedirectToAction("AccessDenied", "Home", new { area = "" });
        }

        [Authorize]
        public IActionResult OurServices()
        {
            return View("About");
        }

        [Authorize]
        public IActionResult ContactUs()
        {
            return View("Contact");
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
