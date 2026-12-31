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

public sealed class ModerationIssuesEndpointTests : IClassFixture<WebApplicationFactory<Program>>
{
    private const string TestScheme = "Test";
    private static readonly Guid ModeratorUserId = Guid.NewGuid();

    private readonly WebApplicationFactory<Program> _factory;
    private readonly FakeIssueRepository _issueRepository = new();
    private readonly FakeIssueModerationRepository _moderationRepository = new();

    public ModerationIssuesEndpointTests(WebApplicationFactory<Program> factory)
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
                services.RemoveAll<IIssueModerationRepository>();

                services.AddSingleton<IIssueRepository>(_issueRepository);
                services.AddSingleton<IIssueModerationRepository>(_moderationRepository);

                services
                    .AddAuthentication(TestScheme)
                    .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(TestScheme, _ => { });
            });
        });
    }

    [Fact]
    public async Task GetQueue_WithoutModeratorRole_ReturnsForbidden()
    {
        var issueId = _issueRepository.SeedIssue(IssuePublicationStatus.PendingReview);
        _moderationRepository.TrackIssue(issueId, IssuePublicationStatus.PendingReview);
        var client = CreateAuthenticatedClient(includeModeratorRole: false);

        var response = await client.GetAsync("/api/v1/moderation/issues");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task GetQueue_WithModeratorRole_ReturnsPendingItems()
    {
        var issueId = _issueRepository.SeedIssue(IssuePublicationStatus.PendingReview);
        _moderationRepository.TrackIssue(issueId, IssuePublicationStatus.PendingReview);
        var client = CreateAuthenticatedClient(includeModeratorRole: true);

        var response = await client.GetAsync("/api/v1/moderation/issues?page=1&pageSize=10");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var queue = await response.Content.ReadFromJsonAsync<List<ModerationQueueItemDto>>();
        Assert.NotNull(queue);
        Assert.Single(queue!);
    }

    [Fact]
    public async Task Approve_WithModeratorRole_TransitionsIssue()
    {
        var issueId = _issueRepository.SeedIssue(IssuePublicationStatus.PendingReview);
        _moderationRepository.TrackIssue(issueId, IssuePublicationStatus.PendingReview);

        var client = CreateAuthenticatedClient(includeModeratorRole: true);

        var response = await client.PostAsJsonAsync($"/api/v1/moderation/issues/{issueId}/approve", new ModerationDecisionRequest("Looks valid"));

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(IssuePublicationStatus.Published, _moderationRepository.GetStatus(issueId));
    }

    [Fact]
    public async Task Approve_WhenIssueNotPending_ReturnsConflict()
    {
        var issueId = _issueRepository.SeedIssue(IssuePublicationStatus.Published);
        _moderationRepository.TrackIssue(issueId, IssuePublicationStatus.Published);

        var client = CreateAuthenticatedClient(includeModeratorRole: true);

        var response = await client.PostAsJsonAsync($"/api/v1/moderation/issues/{issueId}/approve", new ModerationDecisionRequest("Already published"));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    private HttpClient CreateAuthenticatedClient(bool includeModeratorRole)
    {
        var client = _factory.CreateClient();
        var roleFlag = includeModeratorRole ? "moderator" : "user";
        client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue(TestScheme, roleFlag);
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
                "Issue",
                "Description",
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

        public Task<IssueDto> CreateAsync(string title, string description, int categoryId, Guid reportedByUserId, decimal latitude, decimal longitude, CancellationToken cancellationToken)
            => throw new NotSupportedException();

        public Task<IssueDto?> GetByIdAsync(Guid issueId, CancellationToken cancellationToken)
            => Task.FromResult(_issues.TryGetValue(issueId, out var issue) ? issue : null);

        public Task<IssueDto?> UpdateAsync(Guid issueId, string title, string description, int categoryId, decimal latitude, decimal longitude, byte[] expectedRowVersion, CancellationToken cancellationToken)
            => throw new NotSupportedException();

        public Task<IReadOnlyList<NearbyIssueSuggestionDto>> GetNearbyPublishedAsync(decimal latitude, decimal longitude, int radiusMeters, int maxResults, CancellationToken cancellationToken)
            => Task.FromResult<IReadOnlyList<NearbyIssueSuggestionDto>>([]);

        public Task<IReadOnlyList<PublicIssueListItemDto>> GetPublishedInBoundsAsync(decimal minLatitude, decimal maxLatitude, decimal minLongitude, decimal maxLongitude, int? categoryId, string? resolutionStatus, int offset, int pageSize, CancellationToken cancellationToken)
            => Task.FromResult<IReadOnlyList<PublicIssueListItemDto>>([]);

        public Task<IReadOnlyList<IssueStatusHistoryItemDto>> GetStatusHistoryAsync(Guid issueId, CancellationToken cancellationToken)
            => Task.FromResult<IReadOnlyList<IssueStatusHistoryItemDto>>([]);
    }

    private sealed class FakeIssueModerationRepository : IIssueModerationRepository
    {
        private readonly Dictionary<Guid, string> _statuses = new();

        public void TrackIssue(Guid issueId, string status)
        {
            _statuses[issueId] = status;
        }

        public string? GetStatus(Guid issueId)
            => _statuses.TryGetValue(issueId, out var status) ? status : null;

        public Task<IReadOnlyList<ModerationQueueItemDto>> GetPendingQueueAsync(int offset, int pageSize, CancellationToken cancellationToken)
        {
            IReadOnlyList<ModerationQueueItemDto> queue = _statuses
                .Where(x => x.Value == IssuePublicationStatus.PendingReview)
                .Select(x => new ModerationQueueItemDto(x.Key, "Issue", "Description", 1, 44.8125m, 20.4612m, DateTime.UtcNow.AddDays(-1)))
                .Skip(offset)
                .Take(pageSize)
                .ToList();

            return Task.FromResult(queue);
        }

        public Task<bool> ApplyPublicationDecisionAsync(
            Guid issueId,
            Guid moderatorUserId,
            string expectedCurrentStatus,
            string newStatus,
            string action,
            string? reason,
            CancellationToken cancellationToken)
        {
            if (!_statuses.TryGetValue(issueId, out var current) || current != expectedCurrentStatus)
            {
                return Task.FromResult(false);
            }

            _statuses[issueId] = newStatus;
            return Task.FromResult(true);
        }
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
            var header = Request.Headers.Authorization.ToString();
            if (string.IsNullOrWhiteSpace(header) || !header.StartsWith(TestScheme, StringComparison.Ordinal))
            {
                return Task.FromResult(AuthenticateResult.NoResult());
            }

            var parameter = header[TestScheme.Length..].Trim();
            var claims = new List<Claim>
            {
                new("worldpatch:user_id", ModeratorUserId.ToString()),
            };

            if (string.Equals(parameter, "moderator", StringComparison.OrdinalIgnoreCase))
            {
                claims.Add(new Claim(ClaimTypes.Role, "Moderator"));
            }

            var identity = new ClaimsIdentity(claims, TestScheme);
            var principal = new ClaimsPrincipal(identity);
            var ticket = new AuthenticationTicket(principal, TestScheme);

            return Task.FromResult(AuthenticateResult.Success(ticket));
        }
    }
}
