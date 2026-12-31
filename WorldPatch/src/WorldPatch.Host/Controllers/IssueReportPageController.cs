using Microsoft.AspNetCore.Mvc;

namespace WorldPatch.Host.Controllers;

public sealed class IssueReportPageController : Controller
{
    private readonly IConfiguration _configuration;

    public IssueReportPageController(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    [HttpGet("issues/report")]
    public IActionResult Report()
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
