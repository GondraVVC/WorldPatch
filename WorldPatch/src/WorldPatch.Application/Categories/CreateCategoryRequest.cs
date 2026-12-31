namespace WorldPatch.Application.Categories;

public sealed record CreateCategoryRequest(string Name, string Slug, int SortOrder, bool IsActive);
