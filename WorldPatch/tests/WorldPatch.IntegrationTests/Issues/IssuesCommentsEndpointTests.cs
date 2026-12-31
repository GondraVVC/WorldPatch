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

public sealed class IssuesCommentsEndpointTests : IClassFixture<WebApplicationFactory<Program>>
{
    private const string TestScheme = "Test";
    private static readonly Guid TestUserId = Guid.NewGuid();

    private readonly WebApplicationFactory<Program> _factory;
    private readonly FakeIssueRepository _issueRepository = new();
    private readonly FakeIssueCommentRepository _commentRepository = new();

    public IssuesCommentsEndpointTests(WebApplicationFactory<Program> factory)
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
                services.RemoveAll<IIssueCommentRepository>();

                services.AddSingleton<IIssueRepository>(_issueRepository);
                services.AddSingleton<IIssueCommentRepository>(_commentRepository);

                services
                    .AddAuthentication(TestScheme)
                    .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(TestScheme, _ => { });
            });
        });
    }

    [Fact]
    public async Task GetComments_ForPublishedIssue_ReturnsPublishedOnly()
    {
        var issueId = _issueRepository.SeedIssue(IssuePublicationStatus.Published);
        _commentRepository.Seed(issueId, Guid.NewGuid(), "Visible comment", IssueCommentModerationStatus.Published);
        _commentRepository.Seed(issueId, Guid.NewGuid(), "Hidden comment", IssueCommentModerationStatus.Hidden);

        var client = _factory.CreateClient();

        var response = await client.GetAsync($"/api/v1/issues/{issueId}/comments");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var comments = await response.Content.ReadFromJsonAsync<List<IssueCommentDto>>();
        Assert.NotNull(comments);
        Assert.Single(comments!);
        Assert.Equal(IssueCommentModerationStatus.Published, comments[0].ModerationStatus);
        Assert.Equal("Visible comment", comments[0].Body);
    }

    [Fact]
    public async Task GetComments_ForPendingIssue_ReturnsNotFound()
    {
        var issueId = _issueRepository.SeedIssue(IssuePublicationStatus.PendingReview);
        var client = _factory.CreateClient();

        var response = await client.GetAsync($"/api/v1/issues/{issueId}/comments");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task AddComment_WithoutAuthentication_ReturnsUnauthorized()
    {
        var issueId = _issueRepository.SeedIssue(IssuePublicationStatus.Published);
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            $"/api/v1/issues/{issueId}/comments",
            new CreateIssueCommentRequest("New comment"));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task AddComment_OnPublishedIssue_ReturnsCreated()
    {
        var issueId = _issueRepository.SeedIssue(IssuePublicationStatus.Published);
        var client = CreateAuthenticatedClient();

        var response = await client.PostAsJsonAsync(
            $"/api/v1/issues/{issueId}/comments",
            new CreateIssueCommentRequest("Needs attention"));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var comment = await response.Content.ReadFromJsonAsync<IssueCommentDto>();
        Assert.NotNull(comment);
        Assert.Equal(issueId, comment!.IssueId);
        Assert.Equal(TestUserId, comment.UserId);
        Assert.Equal(IssueCommentModerationStatus.Published, comment.ModerationStatus);
    }

    [Fact]
    public async Task AddComment_OnPendingIssue_ReturnsNotFound()
    {
        var issueId = _issueRepository.SeedIssue(IssuePublicationStatus.PendingReview);
        var client = CreateAuthenticatedClient();

        var response = await client.PostAsJsonAsync(
            $"/api/v1/issues/{issueId}/comments",
            new CreateIssueCommentRequest("Needs attention"));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task AddComment_WithEmptyBody_ReturnsBadRequest()
    {
        var issueId = _issueRepository.SeedIssue(IssuePublicationStatus.Published);
        var client = CreateAuthenticatedClient();

        var response = await client.PostAsJsonAsync(
            $"/api/v1/issues/{issueId}/comments",
            new CreateIssueCommentRequest("   "));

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
                "Damaged curb",
                "Curb is broken near crossing.",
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

    private sealed class FakeIssueCommentRepository : IIssueCommentRepository
    {
        private readonly List<IssueCommentDto> _comments = [];

        public void Seed(Guid issueId, Guid userId, string body, string moderationStatus)
        {
            _comments.Add(new IssueCommentDto(
                Guid.NewGuid(),
                issueId,
                userId,
                body,
                moderationStatus,
                DateTime.UtcNow.AddMinutes(-1)));
        }

        public Task<IReadOnlyList<IssueCommentDto>> GetPublishedByIssueIdAsync(
            Guid issueId,
            CancellationToken cancellationToken)
        {
            IReadOnlyList<IssueCommentDto> comments = _comments
                .Where(c => c.IssueId == issueId && c.ModerationStatus == IssueCommentModerationStatus.Published)
                .OrderBy(c => c.CreatedAtUtc)
                .ToList();

            return Task.FromResult(comments);
        }

        public Task<IssueCommentDto> AddAsync(
            Guid issueId,
            Guid userId,
            string body,
            string moderationStatus,
            CancellationToken cancellationToken)
        {
            var comment = new IssueCommentDto(
                Guid.NewGuid(),
                issueId,
                userId,
                body,
                moderationStatus,
                DateTime.UtcNow);

            _comments.Add(comment);
            return Task.FromResult(comment);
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
