using Microsoft.AspNetCore.Mvc;

namespace WorldPatch.Host.Controllers;

public sealed class IssueDiscoveryPageController : Controller
{
    private readonly IConfiguration _configuration;

    public IssueDiscoveryPageController(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    [HttpGet("issues")]
    public IActionResult Index()
    {
        var centerLat = _configuration.GetValue<decimal>("Map:DefaultCenterLatitude", 44.8125m);
        var centerLng = _configuration.GetValue<decimal>("Map:DefaultCenterLongitude", 20.4612m);
        var zoom = _configuration.GetValue<int>("Map:DefaultZoom", 12);

        ViewData["MapDefaultCenterLatitude"] = centerLat;
        ViewData["MapDefaultCenterLongitude"] = centerLng;
        ViewData["MapDefaultZoom"] = zoom;

        return View();
    }
}
