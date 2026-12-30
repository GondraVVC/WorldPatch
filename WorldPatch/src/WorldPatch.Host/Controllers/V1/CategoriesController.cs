using Microsoft.AspNetCore.Mvc;
using WorldPatch.Application.Categories;

namespace WorldPatch.Host.Controllers.V1;

/// <summary>
/// Public, read-only category endpoints. No authentication required;
/// only active categories are ever returned.
/// </summary>
[ApiController]
[Route("api/v1/categories")]
public sealed class CategoriesController : ControllerBase
{
    private readonly ICategoryService _categoryService;

    public CategoriesController(ICategoryService categoryService)
    {
        _categoryService = categoryService;
    }

    /// <summary>
    /// Returns active categories, ordered for display.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<CategoryDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<CategoryDto>>> GetActiveCategories(
 CancellationToken cancellationToken)
    {
        var categories = await _categoryService.GetActiveCategoriesAsync(cancellationToken);
 return Ok(categories);
    }
}
