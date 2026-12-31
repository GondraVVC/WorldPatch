using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using WorldPatch.Application.Categories;

namespace WorldPatch.IntegrationTests.Categories;

public sealed class CategoriesEndpointTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public CategoriesEndpointTests(WebApplicationFactory<Program> factory)
    {
        var fakeRepository = new FakeCategoryRepository();

        _factory = factory.WithWebHostBuilder(builder =>
 {
     builder.ConfigureAppConfiguration((_, configBuilder) =>
     {
  // Skip startup DB migrations; this test replaces the repository
  // with a fake and does not require a live SQL Server instance.
  configBuilder.AddInMemoryCollection(new Dictionary<string, string?>
  {
      ["SkipDatabaseMigration"] = "true",
  });
     });

     builder.ConfigureServices(services =>
     {
  // Replace the real Dapper repository so this test does not
  // require a live SQL Server instance; repository SQL itself
  // is covered separately in Infrastructure integration tests.
  services.RemoveAll<ICategoryRepository>();
  services.AddSingleton<ICategoryRepository>(fakeRepository);
     });
 });
    }

    [Fact]
    public async Task GetCategories_ReturnsOk_WithActiveCategoriesOnly()
    {
        // Arrange
        var client = _factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/v1/categories");

        // Assert
 Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var categories = await response.Content.ReadFromJsonAsync<List<CategoryDto>>();
 Assert.NotNull(categories);
 Assert.Equal(2, categories!.Count);
 Assert.All(categories, c => Assert.False(string.IsNullOrWhiteSpace(c.Slug)));
    }

    [Fact]
    public async Task GetCategories_DoesNotRequireAuthentication()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/v1/categories");

        Assert.NotEqual(HttpStatusCode.Unauthorized, response.StatusCode);
 Assert.NotEqual(HttpStatusCode.Forbidden, response.StatusCode);
    }

    private sealed class FakeCategoryRepository : ICategoryRepository
    {
        public Task<IReadOnlyList<CategoryDto>> GetActiveCategoriesAsync(CancellationToken cancellationToken)
        {
            IReadOnlyList<CategoryDto> categories = new List<CategoryDto>
            {
                new(1, "lighting", "Street lighting", 10),
                new(2, "sidewalks", "Sidewalks and paths", 20),
            };

            return Task.FromResult(categories);
        }

        public Task<IReadOnlyList<AdminCategoryDto>> GetAllAsync(CancellationToken cancellationToken)
            => throw new NotSupportedException();

        public Task<AdminCategoryDto> CreateAsync(CreateCategoryRequest request, CancellationToken cancellationToken)
            => throw new NotSupportedException();

        public Task<AdminCategoryDto?> UpdateAsync(int categoryId, UpdateCategoryRequest request, CancellationToken cancellationToken)
            => throw new NotSupportedException();
    }
}
