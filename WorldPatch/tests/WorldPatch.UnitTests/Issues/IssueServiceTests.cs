using Moq;
using WorldPatch.Application.Issues;

namespace WorldPatch.UnitTests.Issues;

public sealed class IssueServiceTests
{
    private readonly Mock<IIssueRepository> _repositoryMock = new();
    private readonly IssueService _sut;

    public IssueServiceTests()
    {
 _sut = new IssueService(_repositoryMock.Object);
    }

    private static CreateIssueRequest ValidRequest() => new(
        Title: "Broken streetlight",
        Description: "The streetlight on the corner has been out for a week.",
 CategoryId: 1,
        Latitude: 44.8125m,
        Longitude: 20.4612m);

    [Fact]
    public async Task CreateIssueAsync_WithValidRequest_CallsRepositoryAndReturnsResult()
    {
 var reportedByUserId = Guid.NewGuid();
        var request = ValidRequest();
        var expected = new IssueDto(
     Guid.NewGuid(), request.Title, request.Description, request.CategoryId,
     reportedByUserId, request.Latitude, request.Longitude,
     IssuePublicationStatus.PendingReview, IssueResolutionStatus.Open, DateTime.UtcNow, DateTime.UtcNow, [1]);

        _repositoryMock
     .Setup(r => r.CreateAsync(
  request.Title, request.Description, request.CategoryId,
         reportedByUserId, request.Latitude, request.Longitude,
  It.IsAny<CancellationToken>()))
     .ReturnsAsync(expected);

        var result = await _sut.CreateIssueAsync(request, reportedByUserId, CancellationToken.None);

        Assert.Equal(expected, result);
        _repositoryMock.Verify(
     r => r.CreateAsync(
         request.Title, request.Description, request.CategoryId,
  reportedByUserId, request.Latitude, request.Longitude,
         It.IsAny<CancellationToken>()),
     Times.Once);
    }

    [Fact]
    public async Task CreateIssueAsync_WithEmptyReportedByUserId_Throws()
    {
        var request = ValidRequest();

        await Assert.ThrowsAsync<ArgumentException>(
     () => _sut.CreateIssueAsync(request, Guid.Empty, CancellationToken.None));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public async Task CreateIssueAsync_WithMissingTitle_Throws(string? title)
    {
 var request = ValidRequest() with { Title = title! };

        await Assert.ThrowsAsync<ArgumentException>(
     () => _sut.CreateIssueAsync(request, Guid.NewGuid(), CancellationToken.None));
    }

    [Fact]
    public async Task CreateIssueAsync_WithTitleTooLong_Throws()
    {
        var request = ValidRequest() with { Title = new string('a', 201) };

        await Assert.ThrowsAsync<ArgumentException>(
     () => _sut.CreateIssueAsync(request, Guid.NewGuid(), CancellationToken.None));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public async Task CreateIssueAsync_WithMissingDescription_Throws(string? description)
    {
        var request = ValidRequest() with { Description = description! };

        await Assert.ThrowsAsync<ArgumentException>(
     () => _sut.CreateIssueAsync(request, Guid.NewGuid(), CancellationToken.None));
    }

    [Fact]
    public async Task CreateIssueAsync_WithDescriptionTooLong_Throws()
    {
 var request = ValidRequest() with { Description = new string('a', 2001) };

        await Assert.ThrowsAsync<ArgumentException>(
     () => _sut.CreateIssueAsync(request, Guid.NewGuid(), CancellationToken.None));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task CreateIssueAsync_WithInvalidCategoryId_Throws(int categoryId)
    {
        var request = ValidRequest() with { CategoryId = categoryId };

        await Assert.ThrowsAsync<ArgumentException>(
     () => _sut.CreateIssueAsync(request, Guid.NewGuid(), CancellationToken.None));
    }

    [Theory]
    [InlineData(-91)]
    [InlineData(91)]
    public async Task CreateIssueAsync_WithInvalidLatitude_Throws(decimal latitude)
    {
 var request = ValidRequest() with { Latitude = latitude };

 await Assert.ThrowsAsync<ArgumentException>(
     () => _sut.CreateIssueAsync(request, Guid.NewGuid(), CancellationToken.None));
    }

    [Theory]
    [InlineData(-181)]
    [InlineData(181)]
    public async Task CreateIssueAsync_WithInvalidLongitude_Throws(decimal longitude)
    {
        var request = ValidRequest() with { Longitude = longitude };

        await Assert.ThrowsAsync<ArgumentException>(
            () => _sut.CreateIssueAsync(request, Guid.NewGuid(), CancellationToken.None));
    }

    [Fact]
    public async Task GetNearbyPublishedSuggestionsAsync_WithValidInputs_CallsRepository()
    {
        IReadOnlyList<NearbyIssueSuggestionDto> expected =
        [
            new NearbyIssueSuggestionDto(Guid.NewGuid(), "Nearby issue", 1, 44.8125m, 20.4612m, 25, DateTime.UtcNow),
        ];

        _repositoryMock
            .Setup(r => r.GetNearbyPublishedAsync(44.8125m, 20.4612m, 250, 5, It.IsAny<CancellationToken>()))
            .ReturnsAsync(expected);

        var result = await _sut.GetNearbyPublishedSuggestionsAsync(44.8125m, 20.4612m, 250, 5, CancellationToken.None);

        Assert.Equal(expected, result);
    }

    [Fact]
    public async Task GetNearbyPublishedSuggestionsAsync_WithInvalidRadius_Throws()
    {
        await Assert.ThrowsAsync<ArgumentException>(
            () => _sut.GetNearbyPublishedSuggestionsAsync(44.8125m, 20.4612m, 0, 5, CancellationToken.None));
    }
}
