namespace WorldPatch.Domain.Entities;

/// <summary>
/// Represents a classification for issues (e.g. "Lighting", "Sidewalks").
/// </summary>
public sealed class Category
{
    public int Id { get; init; }
    public string Slug { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public bool IsActive { get; init; }
    public int SortOrder { get; init; }
}
