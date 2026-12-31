namespace WorldPatch.Application.Categories;

public sealed class CategoryNotFoundException : Exception
{
    public CategoryNotFoundException(int categoryId)
        : base($"Category '{categoryId}' was not found.")
    {
    }
}

public sealed class CategorySlugConflictException : Exception
{
    public CategorySlugConflictException(string slug)
        : base($"Category slug '{slug}' already exists.")
    {
    }
}
