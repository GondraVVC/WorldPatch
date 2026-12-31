namespace WorldPatch.Application.Categories;

public sealed record AdminCategoryDto(int Id, string Slug, string Name, int SortOrder, bool IsActive);
