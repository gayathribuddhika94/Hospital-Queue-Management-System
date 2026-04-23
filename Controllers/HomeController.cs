using Microsoft.AspNetCore.Mvc;

namespace HealthcareApp.Controllers
{
    public class HomeController : Controller
    {
        public IActionResult Index()
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                var role = User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value;
                return role switch
                {
                    "Admin" => RedirectToAction("Index", "Admin"),
                    _ => RedirectToAction("Index", "Appointments")
                };
            }
            return View();
        }
    }
}
