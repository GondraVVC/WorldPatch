using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using WorldPatch.Application.Categories;

namespace WorldPatch.IntegrationTests.Categories;

public sealed class AdminCategoriesEndpointTests : IClassFixture<WebApplicationFactory<Program>>
{
    private const string TestScheme = "Test";

    private readonly WebApplicationFactory<Program> _factory;
    private readonly FakeCategoryRepository _repository = new();

    public AdminCategoriesEndpointTests(WebApplicationFactory<Program> factory)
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
                services.RemoveAll<ICategoryRepository>();
                services.AddSingleton<ICategoryRepository>(_repository);

                services
                    .AddAuthentication(TestScheme)
                    .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(TestScheme, _ => { });
            });
        });
    }

    [Fact]
    public async Task GetAll_Anonymous_ReturnsUnauthorized()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/v1/admin/categories");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetAll_RegularUser_ReturnsForbidden()
    {
        var client = CreateAuthenticatedClient("user");

        var response = await client.GetAsync("/api/v1/admin/categories");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task GetAll_Moderator_ReturnsForbidden()
    {
        var client = CreateAuthenticatedClient("moderator");

        var response = await client.GetAsync("/api/v1/admin/categories");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task GetAll_Admin_ReturnsOk()
    {
        var client = CreateAuthenticatedClient("admin");

        var response = await client.GetAsync("/api/v1/admin/categories");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task CreateUpdateAndList_Admin_HappyPath()
    {
        var client = CreateAuthenticatedClient("admin");

        var createResponse = await client.PostAsJsonAsync(
            "/api/v1/admin/categories",
            new CreateCategoryRequest("Accessibility", "accessibility", 70, true));

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var created = await createResponse.Content.ReadFromJsonAsync<AdminCategoryDto>();
        Assert.NotNull(created);
        Assert.Equal("accessibility", created!.Slug);

        var updateResponse = await client.PutAsJsonAsync(
            $"/api/v1/admin/categories/{created.Id}",
            new UpdateCategoryRequest("Accessibility and mobility", "accessibility-mobility", 71, false));

        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);
        var updated = await updateResponse.Content.ReadFromJsonAsync<AdminCategoryDto>();
        Assert.NotNull(updated);
        Assert.Equal("accessibility-mobility", updated!.Slug);
        Assert.Equal("Accessibility and mobility", updated.Name);
        Assert.False(updated.IsActive);

        var listResponse = await client.GetAsync("/api/v1/admin/categories");
        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);

        var list = await listResponse.Content.ReadFromJsonAsync<List<AdminCategoryDto>>();
        Assert.NotNull(list);
        Assert.Contains(list!, x => x.Id == created.Id && x.IsActive == false);
        Assert.Contains(list!, x => x.IsActive == false);
    }

    [Fact]
    public async Task Create_InvalidSlug_ReturnsBadRequest()
    {
        var client = CreateAuthenticatedClient("admin");

        var response = await client.PostAsJsonAsync(
            "/api/v1/admin/categories",
            new CreateCategoryRequest("Invalid", "Invalid Slug", 10, true));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Create_DuplicateSlug_ReturnsConflict()
    {
        var client = CreateAuthenticatedClient("admin");

        var response = await client.PostAsJsonAsync(
            "/api/v1/admin/categories",
            new CreateCategoryRequest("Duplicate", "lighting", 30, true));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Update_DuplicateSlug_ReturnsConflict()
    {
        var client = CreateAuthenticatedClient("admin");

        var createResponse = await client.PostAsJsonAsync(
            "/api/v1/admin/categories",
            new CreateCategoryRequest("Transit", "transit", 40, true));

        var created = await createResponse.Content.ReadFromJsonAsync<AdminCategoryDto>();
        Assert.NotNull(created);

        var response = await client.PutAsJsonAsync(
            $"/api/v1/admin/categories/{created!.Id}",
            new UpdateCategoryRequest("Transit", "lighting", 40, true));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    private HttpClient CreateAuthenticatedClient(string role)
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue(TestScheme, role);
        return client;
    }

    private sealed class FakeCategoryRepository : ICategoryRepository
    {
        private readonly List<AdminCategoryDto> _categories =
        [
            new(1, "lighting", "Street lighting", 10, true),
            new(2, "sidewalks", "Sidewalks and paths", 20, false),
        ];

        private int _nextId = 3;

        public Task<IReadOnlyList<CategoryDto>> GetActiveCategoriesAsync(CancellationToken cancellationToken)
        {
            IReadOnlyList<CategoryDto> categories = _categories
                .Where(x => x.IsActive)
                .Select(x => new CategoryDto(x.Id, x.Slug, x.Name, x.SortOrder))
                .OrderBy(x => x.SortOrder)
                .ThenBy(x => x.Name)
                .ToList();

            return Task.FromResult(categories);
        }

        public Task<IReadOnlyList<AdminCategoryDto>> GetAllAsync(CancellationToken cancellationToken)
        {
            IReadOnlyList<AdminCategoryDto> categories = _categories
                .OrderBy(x => x.SortOrder)
                .ThenBy(x => x.Name)
                .ToList();

            return Task.FromResult(categories);
        }

        public Task<AdminCategoryDto> CreateAsync(CreateCategoryRequest request, CancellationToken cancellationToken)
        {
            EnsureUniqueSlug(request.Slug, categoryIdToIgnore: null);

            var created = new AdminCategoryDto(_nextId++, request.Slug, request.Name, request.SortOrder, request.IsActive);
            _categories.Add(created);
            return Task.FromResult(created);
        }

        public Task<AdminCategoryDto?> UpdateAsync(int categoryId, UpdateCategoryRequest request, CancellationToken cancellationToken)
        {
            var existing = _categories.SingleOrDefault(x => x.Id == categoryId);
            if (existing is null)
            {
                return Task.FromResult<AdminCategoryDto?>(null);
            }

            EnsureUniqueSlug(request.Slug, categoryId);

            var updated = existing with
            {
                Name = request.Name,
                Slug = request.Slug,
                SortOrder = request.SortOrder,
                IsActive = request.IsActive,
            };

            var index = _categories.FindIndex(x => x.Id == categoryId);
            _categories[index] = updated;

            return Task.FromResult<AdminCategoryDto?>(updated);
        }

        private void EnsureUniqueSlug(string slug, int? categoryIdToIgnore)
        {
            var duplicate = _categories.Any(x =>
                string.Equals(x.Slug, slug, StringComparison.OrdinalIgnoreCase) &&
                (!categoryIdToIgnore.HasValue || x.Id != categoryIdToIgnore.Value));

            if (duplicate)
            {
                throw new CategorySlugConflictException(slug);
            }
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
            var header = Request.Headers.Authorization.ToString();
            if (string.IsNullOrWhiteSpace(header) || !header.StartsWith(TestScheme, StringComparison.Ordinal))
            {
                return Task.FromResult(AuthenticateResult.NoResult());
            }

            var roleFlag = header[TestScheme.Length..].Trim();
            var claims = new List<Claim>
            {
                new("worldpatch:user_id", Guid.NewGuid().ToString()),
            };

            if (string.Equals(roleFlag, "moderator", StringComparison.OrdinalIgnoreCase))
            {
                claims.Add(new Claim(ClaimTypes.Role, "Moderator"));
            }
            else if (string.Equals(roleFlag, "admin", StringComparison.OrdinalIgnoreCase))
            {
                claims.Add(new Claim(ClaimTypes.Role, "Administrator"));
            }

            var identity = new ClaimsIdentity(claims, TestScheme);
            var principal = new ClaimsPrincipal(identity);
            var ticket = new AuthenticationTicket(principal, TestScheme);

            return Task.FromResult(AuthenticateResult.Success(ticket));
        }
    }
}
