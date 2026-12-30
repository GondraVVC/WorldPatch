namespace WorldPatch.Application.Categories;

/// <summary>
/// Application service for category use cases. Thin wrapper now; grows with
/// business rules (e.g. localization, caching policy) in later milestones.
/// </summary>
public interface ICategoryService
{
    Task<IReadOnlyList<CategoryDto>> GetActiveCategoriesAsync(CancellationToken cancellationToken);
}

public sealed class CategoryService : ICategoryService
{
    private readonly ICategoryRepository _repository;

    public CategoryService(ICategoryRepository repository)
    {
 _repository = repository;
    }

    public Task<IReadOnlyList<CategoryDto>> GetActiveCategoriesAsync(CancellationToken cancellationToken)
        => _repository.GetActiveCategoriesAsync(cancellationToken);
}
