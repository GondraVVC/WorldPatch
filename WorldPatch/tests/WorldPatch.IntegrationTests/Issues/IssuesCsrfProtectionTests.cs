using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using WorldPatch.Application.Issues;

namespace WorldPatch.IntegrationTests.Issues;

public sealed class IssuesCsrfProtectionTests : IClassFixture<WebApplicationFactory<Program>>
{
    private const string TestCookieScheme = "CookieTest";

    private readonly WebApplicationFactory<Program> _factory;

    public IssuesCsrfProtectionTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureAppConfiguration((_, configBuilder) =>
            {
                configBuilder.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["SkipDatabaseMigration"] = "true",
                });
            });

            builder.ConfigureServices(services =>
            {
                services.RemoveAll<IIssueRepository>();
                services.AddSingleton<IIssueRepository>(new FakeIssueRepository());

                services
                    .AddAuthentication(TestCookieScheme)
                    .AddScheme<AuthenticationSchemeOptions, CookieLikeTestAuthHandler>(TestCookieScheme, _ => { });
            });
        });
    }

    [Fact]
    public async Task CreateIssue_WithCookieAuthAndNoCsrfHeader_ReturnsBadRequest()
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue(TestCookieScheme);

        var response = await client.PostAsJsonAsync("/api/v1/issues", new CreateIssueRequest(
            "Broken bench",
            "Wooden bench has broken slats.",
            1,
            44.8125m,
            20.4612m));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private sealed class FakeIssueRepository : IIssueRepository
    {
        public Task<IssueDto> CreateAsync(string title, string description, int categoryId, Guid reportedByUserId, decimal latitude, decimal longitude, CancellationToken cancellationToken)
            => throw new NotSupportedException("Should not reach repository when CSRF validation fails.");

        public Task<IssueDto?> GetByIdAsync(Guid issueId, CancellationToken cancellationToken)
            => Task.FromResult<IssueDto?>(null);

        public Task<IssueDto?> UpdateAsync(Guid issueId, string title, string description, int categoryId, decimal latitude, decimal longitude, byte[] expectedRowVersion, CancellationToken cancellationToken)
            => throw new NotSupportedException("Not used by this test.");

        public Task<IReadOnlyList<NearbyIssueSuggestionDto>> GetNearbyPublishedAsync(decimal latitude, decimal longitude, int radiusMeters, int maxResults, CancellationToken cancellationToken)
            => Task.FromResult<IReadOnlyList<NearbyIssueSuggestionDto>>([]);

        public Task<IReadOnlyList<PublicIssueListItemDto>> GetPublishedInBoundsAsync(
            decimal minLatitude,
            decimal maxLatitude,
            decimal minLongitude,
            decimal maxLongitude,
            int? categoryId,
            string? resolutionStatus,
            int offset,
            int pageSize,
            CancellationToken cancellationToken)
            => Task.FromResult<IReadOnlyList<PublicIssueListItemDto>>([]);

        public Task<IReadOnlyList<IssueStatusHistoryItemDto>> GetStatusHistoryAsync(
            Guid issueId,
            CancellationToken cancellationToken)
            => Task.FromResult<IReadOnlyList<IssueStatusHistoryItemDto>>([]);
    }

    private sealed class CookieLikeTestAuthHandler : AuthenticationHandler<AuthenticationSchemeOptions>
    {
        public CookieLikeTestAuthHandler(
            IOptionsMonitor<AuthenticationSchemeOptions> options,
            ILoggerFactory logger,
            UrlEncoder encoder)
            : base(options, logger, encoder)
        {
        }

        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            if (!Request.Headers.ContainsKey("Authorization"))
            {
                return Task.FromResult(AuthenticateResult.NoResult());
            }

            var claims = new[] { new Claim("worldpatch:user_id", Guid.NewGuid().ToString()) };
            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var principal = new ClaimsPrincipal(identity);
            var ticket = new AuthenticationTicket(principal, CookieAuthenticationDefaults.AuthenticationScheme);

            return Task.FromResult(AuthenticateResult.Success(ticket));
        }
    }
}
