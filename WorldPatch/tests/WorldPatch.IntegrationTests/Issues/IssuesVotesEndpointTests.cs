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

public sealed class IssuesVotesEndpointTests : IClassFixture<WebApplicationFactory<Program>>
{
    private const string TestScheme = "Test";
    private static readonly Guid TestUserId = Guid.NewGuid();

    private readonly WebApplicationFactory<Program> _factory;
    private readonly FakeIssueRepository _issueRepository = new();
    private readonly FakeIssueVoteRepository _voteRepository = new();

    public IssuesVotesEndpointTests(WebApplicationFactory<Program> factory)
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
                services.RemoveAll<IIssueVoteRepository>();

                services.AddSingleton<IIssueRepository>(_issueRepository);
                services.AddSingleton<IIssueVoteRepository>(_voteRepository);

                services
                    .AddAuthentication(TestScheme)
                    .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(TestScheme, _ => { });
            });
        });
    }

    [Fact]
    public async Task AddVote_WithoutAuthentication_ReturnsUnauthorized()
    {
        var issueId = _issueRepository.SeedIssue(IssuePublicationStatus.Published);
        var client = _factory.CreateClient();

        var response = await client.PostAsync($"/api/v1/issues/{issueId}/votes", null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task AddVote_OnPublishedIssue_ReturnsNoContent()
    {
        var issueId = _issueRepository.SeedIssue(IssuePublicationStatus.Published);
        var client = CreateAuthenticatedClient();

        var response = await client.PostAsync($"/api/v1/issues/{issueId}/votes", null);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task AddVote_OnPublishedIssue_IsIdempotent()
    {
        var issueId = _issueRepository.SeedIssue(IssuePublicationStatus.Published);
        var client = CreateAuthenticatedClient();

        var first = await client.PostAsync($"/api/v1/issues/{issueId}/votes", null);
        var second = await client.PostAsync($"/api/v1/issues/{issueId}/votes", null);

        Assert.Equal(HttpStatusCode.NoContent, first.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, second.StatusCode);
        Assert.Equal(1, _voteRepository.GetVoteCount(issueId, TestUserId));
    }

    [Fact]
    public async Task AddVote_OnUnpublishedIssue_ReturnsNotFound()
    {
        var issueId = _issueRepository.SeedIssue(IssuePublicationStatus.PendingReview);
        var client = CreateAuthenticatedClient();

        var response = await client.PostAsync($"/api/v1/issues/{issueId}/votes", null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task RemoveVote_IsIdempotent()
    {
        var issueId = _issueRepository.SeedIssue(IssuePublicationStatus.Published);
        var client = CreateAuthenticatedClient();

        await client.PostAsync($"/api/v1/issues/{issueId}/votes", null);

        var first = await client.DeleteAsync($"/api/v1/issues/{issueId}/votes");
        var second = await client.DeleteAsync($"/api/v1/issues/{issueId}/votes");

        Assert.Equal(HttpStatusCode.NoContent, first.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, second.StatusCode);
        Assert.Equal(0, _voteRepository.GetVoteCount(issueId, TestUserId));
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
                "Broken bench",
                "Bench is broken.",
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

    private sealed class FakeIssueVoteRepository : IIssueVoteRepository
    {
        private readonly HashSet<(Guid IssueId, Guid UserId)> _votes = [];

        public Task AddVoteAsync(Guid issueId, Guid userId, CancellationToken cancellationToken)
        {
            _votes.Add((issueId, userId));
            return Task.CompletedTask;
        }

        public Task RemoveVoteAsync(Guid issueId, Guid userId, CancellationToken cancellationToken)
        {
            _votes.Remove((issueId, userId));
            return Task.CompletedTask;
        }

        public int GetVoteCount(Guid issueId, Guid userId)
            => _votes.Contains((issueId, userId)) ? 1 : 0;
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
