using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.Authentication.MicrosoftAccount;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Options;
using WorldPatch.Application;
using WorldPatch.Application.Users;
using WorldPatch.Infrastructure;
using WorldPatch.Infrastructure.Data;
using WorldPatch.Infrastructure.Images;
using WorldPatch.Infrastructure.Migrations;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddHealthChecks();

builder.Services.AddWorldPatchApplication();
builder.Services.AddWorldPatchInfrastructure(builder.Configuration);

// Authentication: secure HttpOnly SameSite cookie as the browser session,
// Google and Microsoft as external OIDC-capable providers. External sign-in
// never issues an API access token directly; on success we look up or
// provision a local user (see IUserSignInService) and sign in with a cookie
// carrying the local user id as the primary identity.
// External providers are only registered when their ClientId/ClientSecret
// are configured (e.g. via User Secrets), so the app/tests run without them
// in environments where OIDC credentials have not been provisioned yet.
var googleClientId = builder.Configuration["Authentication:Google:ClientId"];
var googleClientSecret = builder.Configuration["Authentication:Google:ClientSecret"];
var microsoftClientId = builder.Configuration["Authentication:Microsoft:ClientId"];
var microsoftClientSecret = builder.Configuration["Authentication:Microsoft:ClientSecret"];

var authenticationBuilder = builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        options.LoginPath = "/account/signin";
        options.AccessDeniedPath = "/account/denied";

        // API requests should receive 401/403 status codes instead of being
        // redirected to a login page that does not exist for JSON clients.
        options.Events.OnRedirectToLogin = context =>
        {
            if (context.Request.Path.StartsWithSegments("/api"))
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                return Task.CompletedTask;
            }

            context.Response.Redirect(context.RedirectUri);
            return Task.CompletedTask;
        };

        options.Events.OnRedirectToAccessDenied = context =>
        {
            if (context.Request.Path.StartsWithSegments("/api"))
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                return Task.CompletedTask;
            }

            context.Response.Redirect(context.RedirectUri);
            return Task.CompletedTask;
        };
    });

if (!string.IsNullOrWhiteSpace(googleClientId) && !string.IsNullOrWhiteSpace(googleClientSecret))
{
    authenticationBuilder.AddGoogle(GoogleDefaults.AuthenticationScheme, options =>
    {
        options.ClientId = googleClientId;
        options.ClientSecret = googleClientSecret;
        options.SignInScheme = CookieAuthenticationDefaults.AuthenticationScheme;
        options.Events.OnCreatingTicket = context => ResolveLocalUserAsync(context.HttpContext, context.Principal!, context.Identity!, GoogleDefaults.AuthenticationScheme);
    });
}

if (!string.IsNullOrWhiteSpace(microsoftClientId) && !string.IsNullOrWhiteSpace(microsoftClientSecret))
{
    authenticationBuilder.AddMicrosoftAccount(MicrosoftAccountDefaults.AuthenticationScheme, options =>
    {
        options.ClientId = microsoftClientId;
        options.ClientSecret = microsoftClientSecret;
        options.SignInScheme = CookieAuthenticationDefaults.AuthenticationScheme;
        options.Events.OnCreatingTicket = context => ResolveLocalUserAsync(context.HttpContext, context.Principal!, context.Identity!, MicrosoftAccountDefaults.AuthenticationScheme);
    });
}

builder.Services.AddAuthorization();

var app = builder.Build();

// Apply versioned SQL migrations at startup. Skippable via configuration so
// integration tests (WebApplicationFactory) can run without a live SQL Server.
if (builder.Configuration.GetValue("SkipDatabaseMigration", false) == false)
{
    var connectionString = builder.Configuration
 .GetSection(SqlServerOptions.SectionName)
 .GetValue<string>(nameof(SqlServerOptions.WorldPatch));

    if (string.IsNullOrWhiteSpace(connectionString))
 {
     throw new InvalidOperationException(
  "Missing ConnectionStrings:WorldPatch configuration value required for migrations.");
    }

    DatabaseMigrator.Migrate(connectionString);
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseExceptionHandler();
app.UseStatusCodePages();

app.UseHttpsRedirection();

// Serve uploaded issue images from local disk under the configured request
// path. Images are already sanitized (EXIF/GPS stripped) before being
// written to disk, so they are safe to serve publicly.
var imageStorageOptions = app.Services.GetRequiredService<IOptions<ImageStorageOptions>>().Value;
Directory.CreateDirectory(imageStorageOptions.RootPath);
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(Path.GetFullPath(imageStorageOptions.RootPath)),
    RequestPath = imageStorageOptions.RequestPath,
});

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks("/health");

app.Run();

// Resolves (finds or creates) the local user for an external sign-in and
// appends a claim carrying the local user id, so downstream code never
// needs to re-derive it from the external issuer/subject.
static async Task ResolveLocalUserAsync(
    HttpContext httpContext,
    ClaimsPrincipal principal,
    ClaimsIdentity identity,
    string issuer)
{
    var subject = principal.FindFirstValue(ClaimTypes.NameIdentifier);
    if (string.IsNullOrWhiteSpace(subject))
    {
        throw new InvalidOperationException(
     $"External provider '{issuer}' did not supply a subject identifier claim.");
    }

    var displayName = principal.FindFirstValue(ClaimTypes.Name) ?? "WorldPatch User";

    var signInService = httpContext.RequestServices.GetRequiredService<IUserSignInService>();
    var user = await signInService.FindOrCreateUserAsync(issuer, subject, displayName, httpContext.RequestAborted);

    identity.AddClaim(new Claim("worldpatch:user_id", user.Id.ToString()));
}

// Exposed so WebApplicationFactory<Program> can be used in integration tests.
public partial class Program
{
}
