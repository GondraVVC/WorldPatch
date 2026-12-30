namespace WorldPatch.Application.Categories;

/// <summary>
/// Public, privacy-safe representation of a category returned by the API.
/// </summary>
public sealed record CategoryDto(int Id, string Slug, string Name, int SortOrder);
