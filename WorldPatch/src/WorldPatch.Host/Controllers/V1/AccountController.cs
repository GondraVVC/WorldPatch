using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WorldPatch.Host.Controllers.V1;

/// <summary>
/// Authenticated-only endpoint used to verify cookie authentication policy
/// end-to-end. Returns the local user id claim attached at sign-in time.
/// Not part of the product feature set; exists to validate M1 auth wiring
/// before issue-reporting endpoints are built in M2.
/// </summary>
[ApiController]
[Route("api/v1/account")]
[Authorize]
public sealed class AccountController : ControllerBase
{
    /// <summary>
    /// Returns the signed-in local user id. Requires authentication; anonymous
    /// requests receive 401.
    /// </summary>
    [HttpGet("me")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public IActionResult GetCurrentUser()
    {
        var userId = User.FindFirstValue("worldpatch:user_id");
 return Ok(new { userId });
    }
}
