using System.Net;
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

public sealed class IssuesFollowersEndpointTests : IClassFixture<WebApplicationFactory<Program>>
{
    private const string TestScheme = "Test";
    private static readonly Guid TestUserId = Guid.NewGuid();

    private readonly WebApplicationFactory<Program> _factory;
    private readonly FakeIssueRepository _issueRepository = new();
    private readonly FakeIssueFollowerRepository _followerRepository = new();

    public IssuesFollowersEndpointTests(WebApplicationFactory<Program> factory)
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
                services.RemoveAll<IIssueFollowerRepository>();

                services.AddSingleton<IIssueRepository>(_issueRepository);
                services.AddSingleton<IIssueFollowerRepository>(_followerRepository);

                services
                    .AddAuthentication(TestScheme)
                    .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(TestScheme, _ => { });
            });
        });
    }

    [Fact]
    public async Task AddFollower_WithoutAuthentication_ReturnsUnauthorized()
    {
        var issueId = _issueRepository.SeedIssue(IssuePublicationStatus.Published);
        var client = _factory.CreateClient();

        var response = await client.PostAsync($"/api/v1/issues/{issueId}/followers", null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task AddFollower_OnPublishedIssue_ReturnsNoContent()
    {
        var issueId = _issueRepository.SeedIssue(IssuePublicationStatus.Published);
        var client = CreateAuthenticatedClient();

        var response = await client.PostAsync($"/api/v1/issues/{issueId}/followers", null);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task AddFollower_OnPublishedIssue_IsIdempotent()
    {
        var issueId = _issueRepository.SeedIssue(IssuePublicationStatus.Published);
        var client = CreateAuthenticatedClient();

        var first = await client.PostAsync($"/api/v1/issues/{issueId}/followers", null);
        var second = await client.PostAsync($"/api/v1/issues/{issueId}/followers", null);

        Assert.Equal(HttpStatusCode.NoContent, first.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, second.StatusCode);
        Assert.Equal(1, _followerRepository.GetFollowerCount(issueId, TestUserId));
    }

    [Fact]
    public async Task AddFollower_OnUnpublishedIssue_ReturnsNotFound()
    {
        var issueId = _issueRepository.SeedIssue(IssuePublicationStatus.PendingReview);
        var client = CreateAuthenticatedClient();

        var response = await client.PostAsync($"/api/v1/issues/{issueId}/followers", null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task RemoveFollower_IsIdempotent()
    {
        var issueId = _issueRepository.SeedIssue(IssuePublicationStatus.Published);
        var client = CreateAuthenticatedClient();

        await client.PostAsync($"/api/v1/issues/{issueId}/followers", null);

        var first = await client.DeleteAsync($"/api/v1/issues/{issueId}/followers");
        var second = await client.DeleteAsync($"/api/v1/issues/{issueId}/followers");

        Assert.Equal(HttpStatusCode.NoContent, first.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, second.StatusCode);
        Assert.Equal(0, _followerRepository.GetFollowerCount(issueId, TestUserId));
    }

    private HttpClient CreateAuthenticatedClient()
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue(TestScheme);
        return client;
    }

    private sealed class FakeIssueRepository : IIssueRepository
    {
        private readonly Dictionary<Guid, IssueDto> _issues = new();

        public Guid SeedIssue(string publicationStatus)
        {
            var issueId = Guid.NewGuid();
            _issues[issueId] = new IssueDto(
                issueId,
                "Damaged crossing",
                "Crossing paint is faded.",
                1,
                Guid.NewGuid(),
                44.8125m,
                20.4612m,
                publicationStatus,
                IssueResolutionStatus.Open,
                DateTime.UtcNow.AddDays(-1),
                DateTime.UtcNow.AddDays(-1),
                [1]);

            return issueId;
        }

        public Task<IssueDto> CreateAsync(
            string title,
            string description,
            int categoryId,
            Guid reportedByUserId,
            decimal latitude,
            decimal longitude,
            CancellationToken cancellationToken)
            => throw new NotSupportedException("Not used by these tests.");

        public Task<IssueDto?> GetByIdAsync(Guid issueId, CancellationToken cancellationToken)
            => Task.FromResult(_issues.TryGetValue(issueId, out var issue) ? issue : null);

        public Task<IssueDto?> UpdateAsync(
            Guid issueId,
            string title,
            string description,
            int categoryId,
            decimal latitude,
            decimal longitude,
            byte[] expectedRowVersion,
            CancellationToken cancellationToken)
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

    private sealed class FakeIssueFollowerRepository : IIssueFollowerRepository
    {
        private readonly HashSet<(Guid IssueId, Guid UserId)> _followers = [];

        public Task AddFollowerAsync(Guid issueId, Guid userId, CancellationToken cancellationToken)
        {
            _followers.Add((issueId, userId));
            return Task.CompletedTask;
        }

        public Task RemoveFollowerAsync(Guid issueId, Guid userId, CancellationToken cancellationToken)
        {
            _followers.Remove((issueId, userId));
            return Task.CompletedTask;
        }

        public int GetFollowerCount(Guid issueId, Guid userId)
            => _followers.Contains((issueId, userId)) ? 1 : 0;
    }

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
