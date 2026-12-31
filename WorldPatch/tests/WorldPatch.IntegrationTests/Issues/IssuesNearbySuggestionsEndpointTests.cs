using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using WorldPatch.Application.Issues;

namespace WorldPatch.IntegrationTests.Issues;

public sealed class IssuesNearbySuggestionsEndpointTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public IssuesNearbySuggestionsEndpointTests(WebApplicationFactory<Program> factory)
    {
        var fakeRepository = new FakeIssueRepository();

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
                services.AddSingleton<IIssueRepository>(fakeRepository);
            });
        });
    }

    [Fact]
    public async Task GetNearbySuggestions_WithValidCoordinates_ReturnsOk()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/v1/issues/nearby-suggestions?latitude=44.8125&longitude=20.4612&radiusMeters=250&maxResults=5");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var suggestions = await response.Content.ReadFromJsonAsync<List<NearbyIssueSuggestionDto>>();
        Assert.NotNull(suggestions);
        Assert.Single(suggestions!);
        Assert.Equal("Broken streetlight", suggestions[0].Title);
    }

    [Fact]
    public async Task GetNearbySuggestions_WithInvalidLatitude_ReturnsBadRequest()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/v1/issues/nearby-suggestions?latitude=99&longitude=20.4612");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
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
            => throw new NotSupportedException("Not used by these tests.");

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
            => throw new NotSupportedException("Not used by these tests.");

        public Task<IReadOnlyList<NearbyIssueSuggestionDto>> GetNearbyPublishedAsync(
            decimal latitude,
            decimal longitude,
            int radiusMeters,
            int maxResults,
            CancellationToken cancellationToken)
        {
            IReadOnlyList<NearbyIssueSuggestionDto> results =
            [
                new NearbyIssueSuggestionDto(
                    Guid.NewGuid(),
                    "Broken streetlight",
                    1,
                    44.8128m,
                    20.4614m,
                    38.5,
                    DateTime.UtcNow.AddDays(-2)),
            ];

            return Task.FromResult(results);
        }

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
}
