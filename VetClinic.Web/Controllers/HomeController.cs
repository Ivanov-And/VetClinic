using Microsoft.AspNetCore.Mvc;

namespace VetClinic.Web.Controllers;

public class HomeController : Controller
{
    public IActionResult Index() => View();
}
