using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using WorldPatch.Application.Users;

namespace WorldPatch.Host.Controllers;

public sealed class AccountPageController : Controller
{
    private readonly IAuthenticationSchemeProvider _schemeProvider;
    private readonly IWebHostEnvironment _environment;
    private readonly IUserSignInService _userSignInService;

    public AccountPageController(
        IAuthenticationSchemeProvider schemeProvider,
        IWebHostEnvironment environment,
        IUserSignInService userSignInService)
    {
        _schemeProvider = schemeProvider;
        _environment = environment;
        _userSignInService = userSignInService;
    }

    [HttpGet("/account/signin")]
    public async Task<IActionResult> SignIn([FromQuery] string? returnUrl = "/issues/report")
    {
        var allSchemes = await _schemeProvider.GetAllSchemesAsync();
        var externalSchemes = allSchemes
            .Where(s => s.Name is not CookieAuthenticationDefaults.AuthenticationScheme)
            .ToList();

        if (externalSchemes.Count > 0)
        {
            var providerScheme = externalSchemes[0].Name;
            return Challenge(new AuthenticationProperties
            {
                RedirectUri = returnUrl,
            }, new[] { providerScheme });
        }

        if (_environment.IsDevelopment())
        {
            var subject = "dev-local-user";
            var user = await _userSignInService.FindOrCreateUserAsync(
                "Development",
                subject,
                "WorldPatch Dev User",
                HttpContext.RequestAborted);

            var claims = new[]
            {
                new Claim("worldpatch:user_id", user.Id.ToString()),
                new Claim(ClaimTypes.Name, user.DisplayName),
                new Claim(ClaimTypes.Role, "Moderator"),
                new Claim(ClaimTypes.Role, "Administrator"),
            };

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var principal = new ClaimsPrincipal(identity);

            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);
            return LocalRedirect(returnUrl ?? "/issues/report");
        }

        return Problem("No external sign-in providers are configured.");
    }

    [HttpPost("/account/signout")]
    public async Task<IActionResult> SignOut([FromQuery] string? returnUrl = "/")
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return LocalRedirect(returnUrl ?? "/");
    }
}
