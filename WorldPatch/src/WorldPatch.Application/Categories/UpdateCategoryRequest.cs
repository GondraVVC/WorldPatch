namespace WorldPatch.Application.Categories;

public sealed record UpdateCategoryRequest(string Name, string Slug, int SortOrder, bool IsActive);
