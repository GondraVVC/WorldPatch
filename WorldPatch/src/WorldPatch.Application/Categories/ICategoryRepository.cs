namespace WorldPatch.Application.Categories;

/// <summary>
/// Read access to category data. Implemented by Infrastructure using Dapper.
/// </summary>
public interface ICategoryRepository
{
    Task<IReadOnlyList<CategoryDto>> GetActiveCategoriesAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<AdminCategoryDto>> GetAllAsync(CancellationToken cancellationToken);

    Task<AdminCategoryDto> CreateAsync(CreateCategoryRequest request, CancellationToken cancellationToken);

    Task<AdminCategoryDto?> UpdateAsync(int categoryId, UpdateCategoryRequest request, CancellationToken cancellationToken);
}
