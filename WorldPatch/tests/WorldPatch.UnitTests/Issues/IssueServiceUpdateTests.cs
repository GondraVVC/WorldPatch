using Moq;
using WorldPatch.Application.Issues;

namespace WorldPatch.UnitTests.Issues;

public sealed class IssueServiceUpdateTests
{
    private readonly Mock<IIssueRepository> _repositoryMock = new();
    private readonly IssueService _sut;

    public IssueServiceUpdateTests()
    {
 _sut = new IssueService(_repositoryMock.Object);
    }

    private static UpdateIssueRequest ValidRequest() => new(
        Title: "Updated title",
 Description: "Updated description of the same issue.",
        CategoryId: 2,
 Latitude: 44.8000m,
        Longitude: 20.4700m,
        RowVersion: [1]);

    private static IssueDto ExistingIssue(Guid issueId, Guid reportedByUserId, string status) => new(
        issueId, "Original title", "Original description", 1, reportedByUserId,
        44.8125m, 20.4612m, status, IssueResolutionStatus.Open, DateTime.UtcNow.AddMinutes(-10), DateTime.UtcNow.AddMinutes(-10), [1]);

    [Fact]
    public async Task UpdateIssueAsync_WithOwnerAndPendingStatus_CallsRepositoryAndReturnsResult()
    {
 var issueId = Guid.NewGuid();
 var ownerId = Guid.NewGuid();
 var existing = ExistingIssue(issueId, ownerId, IssuePublicationStatus.PendingReview);
        var request = ValidRequest();
        var updated = existing with
 {
     Title = request.Title,
     Description = request.Description,
     CategoryId = request.CategoryId,
     Latitude = request.Latitude,
     Longitude = request.Longitude,
        };

        _repositoryMock.Setup(r => r.GetByIdAsync(issueId, It.IsAny<CancellationToken>()))
     .ReturnsAsync(existing);
 _repositoryMock.Setup(r => r.UpdateAsync(
     issueId, request.Title, request.Description, request.CategoryId,
     request.Latitude, request.Longitude, request.RowVersion, It.IsAny<CancellationToken>()))
     .ReturnsAsync(updated);

        var result = await _sut.UpdateIssueAsync(issueId, request, ownerId, CancellationToken.None);

        Assert.Equal(updated, result);
    }

    [Fact]
    public async Task UpdateIssueAsync_WithUnknownIssueId_ThrowsNotFound()
    {
        var issueId = Guid.NewGuid();
 _repositoryMock.Setup(r => r.GetByIdAsync(issueId, It.IsAny<CancellationToken>()))
     .ReturnsAsync((IssueDto?)null);

        await Assert.ThrowsAsync<IssueNotFoundException>(
     () => _sut.UpdateIssueAsync(issueId, ValidRequest(), Guid.NewGuid(), CancellationToken.None));
    }

    [Fact]
    public async Task UpdateIssueAsync_WithNonOwner_ThrowsOwnership()
    {
        var issueId = Guid.NewGuid();
 var ownerId = Guid.NewGuid();
        var otherUserId = Guid.NewGuid();
 var existing = ExistingIssue(issueId, ownerId, IssuePublicationStatus.PendingReview);

        _repositoryMock.Setup(r => r.GetByIdAsync(issueId, It.IsAny<CancellationToken>()))
     .ReturnsAsync(existing);

 await Assert.ThrowsAsync<IssueOwnershipException>(
     () => _sut.UpdateIssueAsync(issueId, ValidRequest(), otherUserId, CancellationToken.None));
    }

    [Theory]
    [InlineData(IssuePublicationStatus.Published)]
    [InlineData(IssuePublicationStatus.Rejected)]
    [InlineData(IssuePublicationStatus.Hidden)]
    public async Task UpdateIssueAsync_WithNonPendingStatus_ThrowsNotEditable(string status)
    {
        var issueId = Guid.NewGuid();
        var ownerId = Guid.NewGuid();
        var existing = ExistingIssue(issueId, ownerId, status);

 _repositoryMock.Setup(r => r.GetByIdAsync(issueId, It.IsAny<CancellationToken>()))
     .ReturnsAsync(existing);

 await Assert.ThrowsAsync<IssueNotEditableException>(
     () => _sut.UpdateIssueAsync(issueId, ValidRequest(), ownerId, CancellationToken.None));
    }

    [Fact]
    public async Task UpdateIssueAsync_WithInvalidTitle_ThrowsArgumentException_AfterOwnershipCheck()
    {
        var issueId = Guid.NewGuid();
        var ownerId = Guid.NewGuid();
 var existing = ExistingIssue(issueId, ownerId, IssuePublicationStatus.PendingReview);
 var invalidRequest = ValidRequest() with { Title = string.Empty };

        _repositoryMock.Setup(r => r.GetByIdAsync(issueId, It.IsAny<CancellationToken>()))
     .ReturnsAsync(existing);

 await Assert.ThrowsAsync<ArgumentException>(
     () => _sut.UpdateIssueAsync(issueId, invalidRequest, ownerId, CancellationToken.None));
    }

    [Fact]
    public async Task UpdateIssueAsync_WithStaleRowVersion_ThrowsConcurrencyException()
    {
        var issueId = Guid.NewGuid();
        var ownerId = Guid.NewGuid();
        var existing = ExistingIssue(issueId, ownerId, IssuePublicationStatus.PendingReview);

        _repositoryMock.Setup(r => r.GetByIdAsync(issueId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existing);
        _repositoryMock.Setup(r => r.UpdateAsync(
                issueId,
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<int>(),
                It.IsAny<decimal>(),
                It.IsAny<decimal>(),
                It.IsAny<byte[]>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((IssueDto?)null);

        await Assert.ThrowsAsync<IssueConcurrencyException>(
            () => _sut.UpdateIssueAsync(issueId, ValidRequest(), ownerId, CancellationToken.None));
    }
}
