using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using WorldPatch.Application.Issues;

namespace WorldPatch.IntegrationTests.Issues;

public sealed class IssuesPublicDetailEndpointTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;
    private readonly FakeIssueRepository _fakeRepository = new();

    public IssuesPublicDetailEndpointTests(WebApplicationFactory<Program> factory)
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
            });
        });
    }

    [Fact]
    public async Task GetPublishedIssueDetail_ForPublishedIssue_ReturnsOkWithHistory()
    {
        var issueId = _fakeRepository.SeedIssue(IssuePublicationStatus.Published);
        var client = _factory.CreateClient();

        var response = await client.GetAsync($"/api/v1/issues/{issueId}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var detail = await response.Content.ReadFromJsonAsync<PublicIssueDetailDto>();
        Assert.NotNull(detail);
        Assert.Equal(issueId, detail!.Id);
        Assert.NotEmpty(detail.StatusHistory);
        Assert.Equal("Publication", detail.StatusHistory[0].StatusType);
    }

    [Fact]
    public async Task GetPublishedIssueDetail_ForPendingIssue_ReturnsNotFound()
    {
        var issueId = _fakeRepository.SeedIssue(IssuePublicationStatus.PendingReview);
        var client = _factory.CreateClient();

        var response = await client.GetAsync($"/api/v1/issues/{issueId}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private sealed class FakeIssueRepository : IIssueRepository
    {
        private readonly Dictionary<Guid, IssueDto> _issues = new();

        public Guid SeedIssue(string publicationStatus)
        {
            var issueId = Guid.NewGuid();
            _issues[issueId] = new IssueDto(
                issueId,
                "Broken sidewalk",
                "Large crack near crossing.",
                2,
                Guid.NewGuid(),
                44.8125m,
                20.4612m,
                publicationStatus,
                IssueResolutionStatus.Open,
                DateTime.UtcNow.AddDays(-2),
                DateTime.UtcNow.AddDays(-1),
                [1]);

            return issueId;
        }

        public Task<IssueDto> CreateAsync(string title, string description, int categoryId, Guid reportedByUserId, decimal latitude, decimal longitude, CancellationToken cancellationToken)
            => throw new NotSupportedException("Not used by these tests.");

        public Task<IssueDto?> GetByIdAsync(Guid issueId, CancellationToken cancellationToken)
            => Task.FromResult(_issues.TryGetValue(issueId, out var issue) ? issue : null);

        public Task<IssueDto?> UpdateAsync(Guid issueId, string title, string description, int categoryId, decimal latitude, decimal longitude, byte[] expectedRowVersion, CancellationToken cancellationToken)
            => throw new NotSupportedException("Not used by these tests.");

        public Task<IReadOnlyList<NearbyIssueSuggestionDto>> GetNearbyPublishedAsync(decimal latitude, decimal longitude, int radiusMeters, int maxResults, CancellationToken cancellationToken)
            => Task.FromResult<IReadOnlyList<NearbyIssueSuggestionDto>>([]);

        public Task<IReadOnlyList<PublicIssueListItemDto>> GetPublishedInBoundsAsync(decimal minLatitude, decimal maxLatitude, decimal minLongitude, decimal maxLongitude, int? categoryId, string? resolutionStatus, int offset, int pageSize, CancellationToken cancellationToken)
            => Task.FromResult<IReadOnlyList<PublicIssueListItemDto>>([]);

        public Task<IReadOnlyList<IssueStatusHistoryItemDto>> GetStatusHistoryAsync(Guid issueId, CancellationToken cancellationToken)
        {
            IReadOnlyList<IssueStatusHistoryItemDto> history =
            [
                new IssueStatusHistoryItemDto("Publication", "PendingReview", "Published", null, DateTime.UtcNow.AddHours(-2)),
            ];

            return Task.FromResult(history);
        }
    }
}
