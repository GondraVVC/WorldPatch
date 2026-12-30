using Moq;
using WorldPatch.Application.Categories;

namespace WorldPatch.UnitTests.Categories;

public sealed class CategoryServiceTests
{
    [Fact]
    public async Task GetActiveCategoriesAsync_DelegatesToRepository_AndReturnsResults()
    {
        // Arrange
        var expected = new List<CategoryDto>
 {
     new(1, "lighting", "Street lighting", 10),
     new(2, "sidewalks", "Sidewalks and paths", 20),
        };

        var repositoryMock = new Mock<ICategoryRepository>();
        repositoryMock
     .Setup(r => r.GetActiveCategoriesAsync(It.IsAny<CancellationToken>()))
     .ReturnsAsync(expected);

        var sut = new CategoryService(repositoryMock.Object);

        // Act
 var result = await sut.GetActiveCategoriesAsync(CancellationToken.None);

 // Assert
        Assert.Equal(expected, result);
        repositoryMock.Verify(
     r => r.GetActiveCategoriesAsync(It.IsAny<CancellationToken>()),
     Times.Once);
    }

    [Fact]
    public async Task GetActiveCategoriesAsync_WhenRepositoryReturnsEmpty_ReturnsEmptyList()
    {
        // Arrange
        var repositoryMock = new Mock<ICategoryRepository>();
        repositoryMock
     .Setup(r => r.GetActiveCategoriesAsync(It.IsAny<CancellationToken>()))
     .ReturnsAsync(Array.Empty<CategoryDto>());

 var sut = new CategoryService(repositoryMock.Object);

        // Act
        var result = await sut.GetActiveCategoriesAsync(CancellationToken.None);

        // Assert
        Assert.Empty(result);
    }
}
