using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using WorldPatch.Application.Issues;

namespace WorldPatch.IntegrationTests.Issues;

public sealed class ModerationIssueFlagsEndpointTests : IClassFixture<WebApplicationFactory<Program>>
{
    private const string TestScheme = "Test";
    private static readonly Guid ModeratorUserId = Guid.NewGuid();

    private readonly WebApplicationFactory<Program> _factory;
    private readonly FakeIssueRepository _issueRepository = new();
    private readonly FakeIssueFlagRepository _flagRepository = new();

    public ModerationIssueFlagsEndpointTests(WebApplicationFactory<Program> factory)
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
                services.RemoveAll<IIssueFlagRepository>();

                services.AddSingleton<IIssueRepository>(_issueRepository);
                services.AddSingleton<IIssueFlagRepository>(_flagRepository);

                services
                    .AddAuthentication(TestScheme)
                    .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(TestScheme, _ => { });
            });
        });
    }

    [Fact]
    public async Task GetPendingFlags_WithoutModeratorRole_ReturnsForbidden()
    {
        _flagRepository.SeedFlag(IssuePublicationStatus.Published, IssueFlagReviewStatus.PendingReview);
        var client = CreateAuthenticatedClient(includeModeratorRole: false);

        var response = await client.GetAsync("/api/v1/moderation/issues/flags");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task GetPendingFlags_WithModeratorRole_ReturnsOnlyPublishedPendingFlags()
    {
        var pendingPublishedId = _flagRepository.SeedFlag(IssuePublicationStatus.Published, IssueFlagReviewStatus.PendingReview);
        _flagRepository.SeedFlag(IssuePublicationStatus.Hidden, IssueFlagReviewStatus.PendingReview);
        _flagRepository.SeedFlag(IssuePublicationStatus.Published, IssueFlagReviewStatus.Reviewed);

        var client = CreateAuthenticatedClient(includeModeratorRole: true);

        var response = await client.GetAsync("/api/v1/moderation/issues/flags?page=1&pageSize=10");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var queue = await response.Content.ReadFromJsonAsync<List<ModerationIssueFlagQueueItemDto>>();
        Assert.NotNull(queue);
        Assert.Single(queue!);
        Assert.Equal(pendingPublishedId, queue[0].Id);
    }

    [Fact]
    public async Task MarkReviewed_WithModeratorRole_TransitionsFlag()
    {
        var flagId = _flagRepository.SeedFlag(IssuePublicationStatus.Published, IssueFlagReviewStatus.PendingReview);
        var client = CreateAuthenticatedClient(includeModeratorRole: true);

        var response = await client.PostAsync($"/api/v1/moderation/issues/flags/{flagId}/reviewed", JsonContent.Create(new { }));

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(IssueFlagReviewStatus.Reviewed, _flagRepository.GetReviewStatus(flagId));
    }

    [Fact]
    public async Task MarkRejected_WhenFlagAlreadyReviewed_ReturnsConflict()
    {
        var flagId = _flagRepository.SeedFlag(IssuePublicationStatus.Published, IssueFlagReviewStatus.Reviewed);
        var client = CreateAuthenticatedClient(includeModeratorRole: true);

        var response = await client.PostAsync($"/api/v1/moderation/issues/flags/{flagId}/rejected", JsonContent.Create(new { }));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task MarkReviewed_WhenFlagNotFound_ReturnsNotFound()
    {
        var client = CreateAuthenticatedClient(includeModeratorRole: true);

        var response = await client.PostAsync($"/api/v1/moderation/issues/flags/{Guid.NewGuid()}/reviewed", JsonContent.Create(new { }));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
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
        public Task<IssueDto> CreateAsync(
            string title,
            string description,
            int categoryId,
            Guid reportedByUserId,
            decimal latitude,
            decimal longitude,
            CancellationToken cancellationToken)
            => throw new NotSupportedException();

        public Task<IssueDto?> GetByIdAsync(Guid issueId, CancellationToken cancellationToken)
            => Task.FromResult<IssueDto?>(null);

        public Task<IssueDto?> UpdateAsync(
            Guid issueId,
            string title,
            string description,
            int categoryId,
            decimal latitude,
            decimal longitude,
            byte[] expectedRowVersion,
            CancellationToken cancellationToken)
            => throw new NotSupportedException();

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

    private sealed class FakeIssueFlagRepository : IIssueFlagRepository
    {
        private readonly Dictionary<Guid, FlagRecord> _flags = new();

        public Guid SeedFlag(string issuePublicationStatus, string reviewStatus)
        {
            var id = Guid.NewGuid();
            _flags[id] = new FlagRecord(
                id,
                Guid.NewGuid(),
                "Damaged crossing",
                "Abusive language",
                DateTime.UtcNow.AddMinutes(-5),
                reviewStatus,
                issuePublicationStatus);

            return id;
        }

        public string? GetReviewStatus(Guid flagId)
            => _flags.TryGetValue(flagId, out var flag) ? flag.ReviewStatus : null;

        public Task<IssueFlagDto> AddAsync(
            Guid issueId,
            Guid reporterUserId,
            string reason,
            string reviewStatus,
            CancellationToken cancellationToken)
        {
            var id = Guid.NewGuid();
            _flags[id] = new FlagRecord(
                id,
                issueId,
                "Damaged crossing",
                reason,
                DateTime.UtcNow,
                reviewStatus,
                IssuePublicationStatus.Published);

            return Task.FromResult(new IssueFlagDto(id, issueId, reporterUserId, reason, reviewStatus, DateTime.UtcNow));
        }

        public Task<IReadOnlyList<ModerationIssueFlagQueueItemDto>> GetPendingQueueAsync(
            int offset,
            int pageSize,
            CancellationToken cancellationToken)
        {
            IReadOnlyList<ModerationIssueFlagQueueItemDto> queue = _flags.Values
                .Where(x => x.ReviewStatus == IssueFlagReviewStatus.PendingReview)
                .Where(x => x.IssuePublicationStatus == IssuePublicationStatus.Published)
                .OrderBy(x => x.CreatedAtUtc)
                .Skip(offset)
                .Take(pageSize)
                .Select(x => new ModerationIssueFlagQueueItemDto(x.Id, x.IssueId, x.IssueTitle, x.Reason, x.CreatedAtUtc))
                .ToList();

            return Task.FromResult(queue);
        }

        public Task<IssueFlagModerationStateDto?> GetModerationStateAsync(Guid flagId, CancellationToken cancellationToken)
        {
            if (!_flags.TryGetValue(flagId, out var flag))
            {
                return Task.FromResult<IssueFlagModerationStateDto?>(null);
            }

            return Task.FromResult<IssueFlagModerationStateDto?>(new IssueFlagModerationStateDto(
                flag.Id,
                flag.ReviewStatus,
                flag.IssuePublicationStatus));
        }

        public Task<bool> ApplyReviewDecisionAsync(
            Guid flagId,
            string expectedCurrentStatus,
            string newStatus,
            CancellationToken cancellationToken)
        {
            if (!_flags.TryGetValue(flagId, out var flag))
            {
                return Task.FromResult(false);
            }

            if (flag.IssuePublicationStatus != IssuePublicationStatus.Published ||
                !string.Equals(flag.ReviewStatus, expectedCurrentStatus, StringComparison.Ordinal))
            {
                return Task.FromResult(false);
            }

            _flags[flagId] = flag with { ReviewStatus = newStatus };
            return Task.FromResult(true);
        }

        private sealed record FlagRecord(
            Guid Id,
            Guid IssueId,
            string IssueTitle,
            string Reason,
            DateTime CreatedAtUtc,
            string ReviewStatus,
            string IssuePublicationStatus);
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
