using System.Net;
using System.Net.Http.Headers;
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
using WorldPatch.Application.Images;
using WorldPatch.Application.Issues;

namespace WorldPatch.IntegrationTests.Issues;

public sealed class IssuesImagesEndpointTests : IClassFixture<WebApplicationFactory<Program>>
{
    private const string TestScheme = "Test";
    private static readonly Guid OwnerUserId = Guid.NewGuid();
    private static readonly Guid OtherUserId = Guid.NewGuid();

    private readonly WebApplicationFactory<Program> _factory;
    private readonly FakeIssueRepository _issueRepository = new();
    private readonly FakeIssueImageRepository _issueImageRepository = new();

    public IssuesImagesEndpointTests(WebApplicationFactory<Program> factory)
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
                services.RemoveAll<IIssueImageRepository>();
                services.RemoveAll<IImageStorage>();

                services.AddSingleton<IIssueRepository>(_issueRepository);
                services.AddSingleton<IIssueImageRepository>(_issueImageRepository);
                services.AddSingleton<IImageStorage, FakeImageStorage>();

                services
                    .AddAuthentication(TestScheme)
                    .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(TestScheme, _ => { });
            });
        });
    }

    [Fact]
    public async Task GetImages_ForPublishedIssue_Anonymous_ReturnsOk()
    {
        var (issueId, _) = SeedIssueWithOneImage(OwnerUserId, IssuePublicationStatus.Published);
        var client = _factory.CreateClient();

        var response = await client.GetAsync($"/api/v1/issues/{issueId}/images");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task GetImages_ForPendingIssue_Anonymous_ReturnsNotFound()
    {
        var (issueId, _) = SeedIssueWithOneImage(OwnerUserId, IssuePublicationStatus.PendingReview);
        var client = _factory.CreateClient();

        var response = await client.GetAsync($"/api/v1/issues/{issueId}/images");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetImages_ForPendingIssue_Owner_ReturnsOk()
    {
        var (issueId, _) = SeedIssueWithOneImage(OwnerUserId, IssuePublicationStatus.PendingReview);
        var client = CreateAuthenticatedClient(OwnerUserId);

        var response = await client.GetAsync($"/api/v1/issues/{issueId}/images");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task GetImages_ForPendingIssue_NonOwner_ReturnsNotFound()
    {
        var (issueId, _) = SeedIssueWithOneImage(OwnerUserId, IssuePublicationStatus.PendingReview);
        var client = CreateAuthenticatedClient(OtherUserId);

        var response = await client.GetAsync($"/api/v1/issues/{issueId}/images");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetImageContent_ForPublishedIssue_Anonymous_ReturnsOk()
    {
        var (issueId, imageId) = SeedIssueWithOneImage(OwnerUserId, IssuePublicationStatus.Published);
        var client = _factory.CreateClient();

        var response = await client.GetAsync($"/api/v1/issues/{issueId}/images/{imageId}/content");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("image/jpeg", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task GetImageContent_ForPendingIssue_Anonymous_ReturnsNotFound()
    {
        var (issueId, imageId) = SeedIssueWithOneImage(OwnerUserId, IssuePublicationStatus.PendingReview);
        var client = _factory.CreateClient();

        var response = await client.GetAsync($"/api/v1/issues/{issueId}/images/{imageId}/content");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetImageContent_ForPendingIssue_Owner_ReturnsOk()
    {
        var (issueId, imageId) = SeedIssueWithOneImage(OwnerUserId, IssuePublicationStatus.PendingReview);
        var client = CreateAuthenticatedClient(OwnerUserId);

        var response = await client.GetAsync($"/api/v1/issues/{issueId}/images/{imageId}/content");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private HttpClient CreateAuthenticatedClient(Guid userId)
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(TestScheme, userId.ToString());
        return client;
    }

    private (Guid IssueId, Guid ImageId) SeedIssueWithOneImage(Guid reportedByUserId, string publicationStatus)
    {
        var issueId = _issueRepository.SeedIssue(reportedByUserId, publicationStatus);
        var imageId = _issueImageRepository.SeedImage(issueId);
        return (issueId, imageId);
    }

    private sealed class FakeIssueRepository : IIssueRepository
    {
        private readonly Dictionary<Guid, IssueDto> _issues = new();

        public Guid SeedIssue(Guid reportedByUserId, string publicationStatus)
        {
            var id = Guid.NewGuid();
            _issues[id] = new IssueDto(
                id,
                "Title",
                "Description",
                1,
                reportedByUserId,
                44.8125m,
                20.4612m,
                publicationStatus,
                IssueResolutionStatus.Open,
                DateTime.UtcNow,
                DateTime.UtcNow,
                [1]);
            return id;
        }

        public Task<IssueDto?> GetByIdAsync(Guid issueId, CancellationToken cancellationToken)
            => Task.FromResult(_issues.TryGetValue(issueId, out var issue) ? issue : null);

        public Task<IssueDto> CreateAsync(
            string title,
            string description,
            int categoryId,
            Guid reportedByUserId,
            decimal latitude,
            decimal longitude,
            CancellationToken cancellationToken)
            => throw new NotSupportedException("Not used by these tests.");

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

    private sealed class FakeIssueImageRepository : IIssueImageRepository
    {
        private readonly Dictionary<Guid, List<IssueImageRecord>> _imagesByIssue = new();

        public Guid SeedImage(Guid issueId)
        {
            var imageId = Guid.NewGuid();
            _imagesByIssue[issueId] =
            [
                new IssueImageRecord(
                    imageId,
                    issueId,
                    "fake-key.jpg",
                    "image/jpeg",
                    1024,
                    0,
                    DateTime.UtcNow),
            ];

            return imageId;
        }

        public Task<int> CountByIssueIdAsync(Guid issueId, CancellationToken cancellationToken)
            => Task.FromResult(_imagesByIssue.TryGetValue(issueId, out var records) ? records.Count : 0);

        public Task<IssueImageRecord> AddAsync(
            Guid issueId,
            string storageKey,
            string contentType,
            int fileSizeBytes,
            CancellationToken cancellationToken)
            => throw new NotSupportedException("Not used by these tests.");

        public Task<IReadOnlyList<IssueImageRecord>> GetByIssueIdAsync(Guid issueId, CancellationToken cancellationToken)
        {
            IReadOnlyList<IssueImageRecord> records = _imagesByIssue.TryGetValue(issueId, out var value)
                ? value
                : [];
            return Task.FromResult(records);
        }

        public Task<IssueImageRecord?> GetByIdAsync(Guid imageId, CancellationToken cancellationToken)
        {
            var record = _imagesByIssue.Values
                .SelectMany(records => records)
                .FirstOrDefault(record => record.Id == imageId);

            return Task.FromResult(record);
        }
    }

    private sealed class FakeImageStorage : IImageStorage
    {
        public Task<string> SaveAsync(byte[] content, string fileExtension, CancellationToken cancellationToken)
            => throw new NotSupportedException("Not used by these tests.");

        public Task<byte[]?> GetAsync(string storageKey, CancellationToken cancellationToken)
            => Task.FromResult<byte[]?>([1, 2, 3]);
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
