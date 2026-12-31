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

public sealed class IssuesUpdateEndpointTests : IClassFixture<WebApplicationFactory<Program>>
{
    private const string TestScheme = "Test";
    private static readonly Guid OwnerUserId = Guid.NewGuid();
    private static readonly Guid OtherUserId = Guid.NewGuid();

    private readonly WebApplicationFactory<Program> _factory;
    private readonly FakeIssueRepository _fakeRepository = new();

    public IssuesUpdateEndpointTests(WebApplicationFactory<Program> factory)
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
  services.AddSingleton<IIssueRepository>(_fakeRepository);

  services
      .AddAuthentication(TestScheme)
      .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(TestScheme, _ => { });
     });
 });
    }

    [Fact]
    public async Task UpdateIssue_WithoutAuthentication_ReturnsUnauthorized()
    {
 var client = _factory.CreateClient();
        var issueId = _fakeRepository.SeedPendingIssue(OwnerUserId);
        var rowVersion = _fakeRepository.GetRowVersion(issueId);

 var response = await client.PutAsJsonAsync($"/api/v1/issues/{issueId}", ValidUpdateRequest(rowVersion));

 Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task UpdateIssue_AsOwner_WhilePending_ReturnsOk()
    {
        var issueId = _fakeRepository.SeedPendingIssue(OwnerUserId);
 var client = CreateAuthenticatedClient(OwnerUserId);

 var rowVersion = _fakeRepository.GetRowVersion(issueId);
 var response = await client.PutAsJsonAsync($"/api/v1/issues/{issueId}", ValidUpdateRequest(rowVersion));

 Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task UpdateIssue_AsNonOwner_ReturnsForbidden()
    {
        var issueId = _fakeRepository.SeedPendingIssue(OwnerUserId);
 var client = CreateAuthenticatedClient(OtherUserId);
        var rowVersion = _fakeRepository.GetRowVersion(issueId);

        var response = await client.PutAsJsonAsync($"/api/v1/issues/{issueId}", ValidUpdateRequest(rowVersion));

 Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task UpdateIssue_WhenAlreadyPublished_ReturnsConflict()
    {
        var issueId = _fakeRepository.SeedIssue(OwnerUserId, IssuePublicationStatus.Published);
 var client = CreateAuthenticatedClient(OwnerUserId);
        var rowVersion = _fakeRepository.GetRowVersion(issueId);

 var response = await client.PutAsJsonAsync($"/api/v1/issues/{issueId}", ValidUpdateRequest(rowVersion));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task UpdateIssue_WithUnknownId_ReturnsNotFound()
    {
        var client = CreateAuthenticatedClient(OwnerUserId);

 var response = await client.PutAsJsonAsync($"/api/v1/issues/{Guid.NewGuid()}", ValidUpdateRequest([1]));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task UpdateIssue_WithStaleRowVersion_ReturnsConflict()
    {
        var issueId = _fakeRepository.SeedPendingIssue(OwnerUserId);
        var client = CreateAuthenticatedClient(OwnerUserId);

        var response = await client.PutAsJsonAsync($"/api/v1/issues/{issueId}", ValidUpdateRequest([9, 9]));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    private HttpClient CreateAuthenticatedClient(Guid userId)
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
     new System.Net.Http.Headers.AuthenticationHeaderValue(TestScheme, userId.ToString());
 return client;
    }

    private static UpdateIssueRequest ValidUpdateRequest(byte[] rowVersion) => new(
        Title: "Updated streetlight report",
        Description: "Updated description with more detail.",
        CategoryId: 1,
 Latitude: 44.8125m,
        Longitude: 20.4612m,
        RowVersion: rowVersion);

    private sealed class FakeIssueRepository : IIssueRepository
    {
        private readonly Dictionary<Guid, IssueDto> _issues = new();

        public Guid SeedPendingIssue(Guid reportedByUserId) => SeedIssue(reportedByUserId, IssuePublicationStatus.PendingReview);

 public Guid SeedIssue(Guid reportedByUserId, string status)
 {
     var id = Guid.NewGuid();
     _issues[id] = new IssueDto(
  id, "Original title", "Original description", 1, reportedByUserId,
     44.8125m, 20.4612m, status, IssueResolutionStatus.Open, DateTime.UtcNow, DateTime.UtcNow, [1]);
     return id;
        }

        public byte[] GetRowVersion(Guid issueId) => _issues[issueId].RowVersion;

        public Task<IssueDto> CreateAsync(
     string title, string description, int categoryId, Guid reportedByUserId,
     decimal latitude, decimal longitude, CancellationToken cancellationToken)
 {
     var issue = new IssueDto(
  Guid.NewGuid(), title, description, categoryId, reportedByUserId,
  latitude, longitude, IssuePublicationStatus.PendingReview, IssueResolutionStatus.Open, DateTime.UtcNow, DateTime.UtcNow, [1]);
     _issues[issue.Id] = issue;
     return Task.FromResult(issue);
 }

        public Task<IssueDto?> GetByIdAsync(Guid issueId, CancellationToken cancellationToken)
     => Task.FromResult(_issues.TryGetValue(issueId, out var issue) ? issue : null);

 public Task<IssueDto?> UpdateAsync(
     Guid issueId, string title, string description, int categoryId,
     decimal latitude, decimal longitude, byte[] expectedRowVersion, CancellationToken cancellationToken)
        {
     var existing = _issues[issueId];
     if (!existing.RowVersion.SequenceEqual(expectedRowVersion))
     {
         return Task.FromResult<IssueDto?>(null);
     }

     var updated = existing with
     {
  Title = title,
  Description = description,
  CategoryId = categoryId,
  Latitude = latitude,
  Longitude = longitude,
  UpdatedAtUtc = DateTime.UtcNow,
  RowVersion = [(byte)(existing.RowVersion[0] + 1)],
     };
     _issues[issueId] = updated;
     return Task.FromResult<IssueDto?>(updated);
 }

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
    /// Minimal authentication handler that signs in whichever user id is
    /// supplied as the "Authorization: Test &lt;userId&gt;" header parameter,
    /// so ownership-vs-non-owner scenarios can be tested without a real OIDC
    /// provider.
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
     var header = Request.Headers.Authorization.ToString();
     if (string.IsNullOrWhiteSpace(header) || !header.StartsWith(TestScheme, StringComparison.Ordinal))
     {
  return Task.FromResult(AuthenticateResult.NoResult());
     }

     var userIdText = header[TestScheme.Length..].Trim();
     if (!Guid.TryParse(userIdText, out var userId))
     {
  return Task.FromResult(AuthenticateResult.Fail("Invalid test user id."));
     }

     var claims = new[] { new Claim("worldpatch:user_id", userId.ToString()) };
     var identity = new ClaimsIdentity(claims, TestScheme);
     var principal = new ClaimsPrincipal(identity);
     var ticket = new AuthenticationTicket(principal, TestScheme);

     return Task.FromResult(AuthenticateResult.Success(ticket));
        }
    }
}
