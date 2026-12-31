using System.Text.RegularExpressions;

namespace WorldPatch.Application.Categories;

/// <summary>
/// Application service for category use cases. Thin wrapper now; grows with
/// business rules (e.g. localization, caching policy) in later milestones.
/// </summary>
public interface ICategoryService
{
    Task<IReadOnlyList<CategoryDto>> GetActiveCategoriesAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<AdminCategoryDto>> GetAllCategoriesAsync(CancellationToken cancellationToken);

    Task<AdminCategoryDto> CreateCategoryAsync(CreateCategoryRequest request, CancellationToken cancellationToken);

    Task<AdminCategoryDto> UpdateCategoryAsync(int categoryId, UpdateCategoryRequest request, CancellationToken cancellationToken);
}

public sealed class CategoryService : ICategoryService
{
    private static readonly Regex SlugRegex = new("^[a-z0-9-]+$", RegexOptions.Compiled);

    private readonly ICategoryRepository _repository;

    public CategoryService(ICategoryRepository repository)
    {
 _repository = repository;
    }

    public Task<IReadOnlyList<CategoryDto>> GetActiveCategoriesAsync(CancellationToken cancellationToken)
        => _repository.GetActiveCategoriesAsync(cancellationToken);

    public Task<IReadOnlyList<AdminCategoryDto>> GetAllCategoriesAsync(CancellationToken cancellationToken)
        => _repository.GetAllAsync(cancellationToken);

    public async Task<AdminCategoryDto> CreateCategoryAsync(CreateCategoryRequest request, CancellationToken cancellationToken)
    {
        var normalized = NormalizeAndValidate(request.Name, request.Slug, request.SortOrder, request.IsActive);

        try
        {
            return await _repository.CreateAsync(normalized, cancellationToken);
        }
        catch (CategorySlugConflictException)
        {
            throw;
        }
    }

    public async Task<AdminCategoryDto> UpdateCategoryAsync(int categoryId, UpdateCategoryRequest request, CancellationToken cancellationToken)
    {
        if (categoryId <= 0)
        {
            throw new ArgumentException("Category id must be greater than 0.", nameof(categoryId));
        }

        var normalized = NormalizeAndValidate(request.Name, request.Slug, request.SortOrder, request.IsActive);

        AdminCategoryDto? updated;
        try
        {
            updated = await _repository.UpdateAsync(
                categoryId,
                new UpdateCategoryRequest(normalized.Name, normalized.Slug, normalized.SortOrder, normalized.IsActive),
                cancellationToken);
        }
        catch (CategorySlugConflictException)
        {
            throw;
        }

        return updated ?? throw new CategoryNotFoundException(categoryId);
    }

    private static CreateCategoryRequest NormalizeAndValidate(string name, string slug, int sortOrder, bool isActive)
    {
        var normalizedName = name?.Trim() ?? string.Empty;
        var normalizedSlug = slug?.Trim().ToLowerInvariant() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(normalizedName))
        {
            throw new ArgumentException("Category name is required.", nameof(name));
        }

        if (normalizedName.Length > 200)
        {
            throw new ArgumentException("Category name must be 200 characters or fewer.", nameof(name));
        }

        if (string.IsNullOrWhiteSpace(normalizedSlug))
        {
            throw new ArgumentException("Category slug is required.", nameof(slug));
        }

        if (normalizedSlug.Length > 100)
        {
            throw new ArgumentException("Category slug must be 100 characters or fewer.", nameof(slug));
        }

        if (!SlugRegex.IsMatch(normalizedSlug))
        {
            throw new ArgumentException("Category slug may contain only lowercase letters, numbers, and hyphens.", nameof(slug));
        }

        return new CreateCategoryRequest(normalizedName, normalizedSlug, sortOrder, isActive);
    }
}
