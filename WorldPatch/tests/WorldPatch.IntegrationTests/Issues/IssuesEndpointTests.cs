using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using WorldPatch.Application.Issues;

namespace WorldPatch.IntegrationTests.Issues;

public sealed class IssuesEndpointTests : IClassFixture<WebApplicationFactory<Program>>
{
    private const string TestScheme = "Test";
    private static readonly Guid TestUserId = Guid.NewGuid();

    private readonly WebApplicationFactory<Program> _factory;
    private readonly FakeIssueRepository _fakeRepository = new();

    public IssuesEndpointTests(WebApplicationFactory<Program> factory)
    {
 _factory = factory.WithWebHostBuilder(builder =>
 {
     builder.ConfigureAppConfiguration((_, configBuilder) =>
     {
  // Skip startup DB migrations; this test replaces the repository
  // with a fake and does not require a live SQL Server instance.
         configBuilder.AddInMemoryCollection(new Dictionary<string, string?>
  {
      ["SkipDatabaseMigration"] = "true",
  });
     });

     builder.ConfigureServices(services =>
     {
  // Replace the real Dapper repository so this test does not
  // require a live SQL Server instance; repository SQL itself
  // is covered separately in Infrastructure integration tests.
  services.RemoveAll<IIssueRepository>();
         services.AddSingleton<IIssueRepository>(_fakeRepository);

         // Register a test authentication scheme so authenticated-POST
  // tests can simulate a signed-in user without exercising the
         // real Google/Microsoft OIDC flow.
  services
      .AddAuthentication(TestScheme)
      .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(TestScheme, _ => { });
     });
 });
    }

    [Fact]
    public async Task CreateIssue_WithoutAuthentication_ReturnsUnauthorized()
    {
 var client = _factory.CreateClient();

 var response = await client.PostAsJsonAsync("/api/v1/issues", ValidRequest());

 Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task CreateIssue_WithValidRequest_ReturnsCreated_WithPendingStatus()
    {
 var client = CreateAuthenticatedClient();

        var response = await client.PostAsJsonAsync("/api/v1/issues", ValidRequest());

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var issue = await response.Content.ReadFromJsonAsync<IssueDto>();
        Assert.NotNull(issue);
 Assert.Equal(IssuePublicationStatus.PendingReview, issue!.PublicationStatus);
 Assert.Equal(IssueResolutionStatus.Open, issue.ResolutionStatus);
        Assert.Equal(TestUserId, issue.ReportedByUserId);
    }

    [Fact]
    public async Task CreateIssue_WithMissingTitle_ReturnsBadRequest()
    {
 var client = CreateAuthenticatedClient();
        var invalidRequest = ValidRequest() with { Title = string.Empty };

        var response = await client.PostAsJsonAsync("/api/v1/issues", invalidRequest);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private HttpClient CreateAuthenticatedClient()
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
     new System.Net.Http.Headers.AuthenticationHeaderValue(TestScheme);
        return client;
    }

    private static CreateIssueRequest ValidRequest() => new(
 Title: "Broken streetlight",
        Description: "The streetlight on the corner has been out for a week.",
        CategoryId: 1,
        Latitude: 44.8125m,
 Longitude: 20.4612m);

    private sealed class FakeIssueRepository : IIssueRepository
    {
 public Task<IssueDto> CreateAsync(
            string title,
     string description,
     int categoryId,
     Guid reportedByUserId,
     decimal latitude,
     decimal longitude,
     CancellationToken cancellationToken)
 {
     var issue = new IssueDto(
  Guid.NewGuid(), title, description, categoryId, reportedByUserId,
  latitude, longitude, IssuePublicationStatus.PendingReview, IssueResolutionStatus.Open, DateTime.UtcNow, DateTime.UtcNow, [1]);

     return Task.FromResult(issue);
 }

 public Task<IssueDto?> GetByIdAsync(Guid issueId, CancellationToken cancellationToken)
     => Task.FromResult<IssueDto?>(null);

 public Task<IssueDto?> UpdateAsync(
     Guid issueId, string title, string description, int categoryId,
     decimal latitude, decimal longitude, byte[] expectedRowVersion, CancellationToken cancellationToken)
     => throw new NotSupportedException("Not used by these tests.");

        public Task<IReadOnlyList<NearbyIssueSuggestionDto>> GetNearbyPublishedAsync(
            decimal latitude,
            decimal longitude,
            int radiusMeters,
            int maxResults,
            CancellationToken cancellationToken)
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

    /// <summary>
    /// Minimal authentication handler that signs in a fixed test user whenever
    /// the standard "Authorization: Test" header is present, so integration
    /// tests can exercise [Authorize] endpoints without a real OIDC provider.
    /// </summary>
    private sealed class TestAuthHandler : AuthenticationHandler<AuthenticationSchemeOptions>
    {
 public TestAuthHandler(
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

     var claims = new[] { new Claim("worldpatch:user_id", TestUserId.ToString()) };
     var identity = new ClaimsIdentity(claims, TestScheme);
     var principal = new ClaimsPrincipal(identity);
     var ticket = new AuthenticationTicket(principal, TestScheme);

     return Task.FromResult(AuthenticateResult.Success(ticket));
        }
    }
}
