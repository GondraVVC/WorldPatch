namespace WorldPatch.Application.Categories;

/// <summary>
/// Read access to category data. Implemented by Infrastructure using Dapper.
/// </summary>
public interface ICategoryRepository
{
    Task<IReadOnlyList<CategoryDto>> GetActiveCategoriesAsync(CancellationToken cancellationToken);
}
