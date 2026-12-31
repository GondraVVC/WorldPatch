using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace WorldPatch.Host.Security;

/// <summary>
/// Validates antiforgery tokens only for cookie-authenticated requests.
/// Non-cookie auth schemes (e.g. API token schemes used in tests) are not
/// subject to this check.
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class ValidateCookieAntiforgeryTokenAttribute : Attribute, IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var identity = context.HttpContext.User.Identity;
        if (identity?.IsAuthenticated != true ||
            !string.Equals(identity.AuthenticationType, CookieAuthenticationDefaults.AuthenticationScheme, StringComparison.Ordinal))
        {
            await next();
            return;
        }

        var antiforgery = context.HttpContext.RequestServices.GetRequiredService<IAntiforgery>();

        try
        {
            await antiforgery.ValidateRequestAsync(context.HttpContext);
            await next();
        }
        catch (Exception ex) when (ex is AntiforgeryValidationException or InvalidOperationException)
        {
            context.Result = new BadRequestObjectResult("Missing or invalid CSRF token.");
        }
    }
}
