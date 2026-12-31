using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WorldPatch.Host.Controllers;

[Authorize(Roles = "Moderator,Administrator")]
public sealed class ModerationPageController : Controller
{
    [HttpGet("moderation/issues")]
    public IActionResult Issues()
    {
        return View();
    }

    [Authorize(Roles = "Administrator")]
    [HttpGet("moderation/categories")]
    public IActionResult Categories()
    {
        return View();
    }
}
