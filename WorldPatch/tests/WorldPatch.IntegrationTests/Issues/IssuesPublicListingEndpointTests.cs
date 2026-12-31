using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using WorldPatch.Application.Issues;

namespace WorldPatch.IntegrationTests.Issues;

public sealed class IssuesPublicListingEndpointTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public IssuesPublicListingEndpointTests(WebApplicationFactory<Program> factory)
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
    public async Task GetPublishedIssues_AllowsAnonymousAndReturnsPublicSafePayload()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/v1/issues?minLatitude=44.7&maxLatitude=44.9&minLongitude=20.3&maxLongitude=20.6&page=1&pageSize=10");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var json = await response.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(json);

        Assert.Equal(JsonValueKind.Array, document.RootElement.ValueKind);
        var firstItem = document.RootElement.EnumerateArray().Single();
        Assert.Equal("Broken streetlight", firstItem.GetProperty("title").GetString());
        Assert.False(firstItem.TryGetProperty("reportedByUserId", out _));
    }

    [Fact]
    public async Task GetPublishedIssues_WithInvalidBounds_ReturnsBadRequest()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/v1/issues?minLatitude=44.9&maxLatitude=44.7&minLongitude=20.3&maxLongitude=20.6");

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
        {
            IReadOnlyList<PublicIssueListItemDto> issues =
            [
                new PublicIssueListItemDto(
                    Guid.NewGuid(),
                    "Broken streetlight",
                    1,
                    44.8125m,
                    20.4612m,
                    IssueResolutionStatus.Open,
                    DateTime.UtcNow.AddDays(-1),
                    DateTime.UtcNow.AddDays(-1)),
            ];

            return Task.FromResult(issues);
        }

        public Task<IReadOnlyList<IssueStatusHistoryItemDto>> GetStatusHistoryAsync(
            Guid issueId,
            CancellationToken cancellationToken)
            => Task.FromResult<IReadOnlyList<IssueStatusHistoryItemDto>>([]);
    }
}
