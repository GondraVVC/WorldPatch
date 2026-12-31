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

public sealed class IssuesFlagsEndpointTests : IClassFixture<WebApplicationFactory<Program>>
{
    private const string TestScheme = "Test";
    private static readonly Guid TestUserId = Guid.NewGuid();

    private readonly WebApplicationFactory<Program> _factory;
    private readonly FakeIssueRepository _issueRepository = new();
    private readonly FakeIssueFlagRepository _flagRepository = new();

    public IssuesFlagsEndpointTests(WebApplicationFactory<Program> factory)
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
    public async Task AddFlag_WithoutAuthentication_ReturnsUnauthorized()
    {
        var issueId = _issueRepository.SeedIssue(IssuePublicationStatus.Published);
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            $"/api/v1/issues/{issueId}/flags",
            new CreateIssueFlagRequest("Abusive content"));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task AddFlag_OnPublishedIssue_ReturnsCreated()
    {
        var issueId = _issueRepository.SeedIssue(IssuePublicationStatus.Published);
        var client = CreateAuthenticatedClient();

        var response = await client.PostAsJsonAsync(
            $"/api/v1/issues/{issueId}/flags",
            new CreateIssueFlagRequest("Contains abusive language."));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var flag = await response.Content.ReadFromJsonAsync<IssueFlagDto>();
        Assert.NotNull(flag);
        Assert.Equal(issueId, flag!.IssueId);
        Assert.Equal(TestUserId, flag.ReporterUserId);
        Assert.Equal(IssueFlagReviewStatus.PendingReview, flag.ReviewStatus);
    }

    [Fact]
    public async Task AddFlag_OnUnpublishedIssue_ReturnsNotFound()
    {
        var issueId = _issueRepository.SeedIssue(IssuePublicationStatus.PendingReview);
        var client = CreateAuthenticatedClient();

        var response = await client.PostAsJsonAsync(
            $"/api/v1/issues/{issueId}/flags",
            new CreateIssueFlagRequest("Contains abusive language."));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task AddFlag_WithEmptyReason_ReturnsBadRequest()
    {
        var issueId = _issueRepository.SeedIssue(IssuePublicationStatus.Published);
        var client = CreateAuthenticatedClient();

        var response = await client.PostAsJsonAsync(
            $"/api/v1/issues/{issueId}/flags",
            new CreateIssueFlagRequest("   "));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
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

    private sealed class FakeIssueFlagRepository : IIssueFlagRepository
    {
        private readonly List<IssueFlagDto> _flags = [];

        public Task<IssueFlagDto> AddAsync(
            Guid issueId,
            Guid reporterUserId,
            string reason,
            string reviewStatus,
            CancellationToken cancellationToken)
        {
            var flag = new IssueFlagDto(
                Guid.NewGuid(),
                issueId,
                reporterUserId,
                reason,
                reviewStatus,
                DateTime.UtcNow);

            _flags.Add(flag);
            return Task.FromResult(flag);
        }

        public Task<IReadOnlyList<ModerationIssueFlagQueueItemDto>> GetPendingQueueAsync(
            int offset,
            int pageSize,
            CancellationToken cancellationToken)
            => Task.FromResult<IReadOnlyList<ModerationIssueFlagQueueItemDto>>([]);

        public Task<IssueFlagModerationStateDto?> GetModerationStateAsync(
            Guid flagId,
            CancellationToken cancellationToken)
            => Task.FromResult<IssueFlagModerationStateDto?>(null);

        public Task<bool> ApplyReviewDecisionAsync(
            Guid flagId,
            string expectedCurrentStatus,
            string newStatus,
            CancellationToken cancellationToken)
            => Task.FromResult(false);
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
