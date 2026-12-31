using Microsoft.AspNetCore.Mvc;

namespace WorldPatch.Host.Controllers;

public sealed class HomeController : Controller
{
    [HttpGet]
    public IActionResult Index()
    {
        return View();
    }
}
