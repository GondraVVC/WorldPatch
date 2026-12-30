using Dapper;
using WorldPatch.Application.Categories;
using WorldPatch.Infrastructure.Data;

namespace WorldPatch.Infrastructure.Categories;

/// <summary>
/// Dapper-based read repository for Categories. Uses parameterized SQL and
/// short-lived connections per the architecture guidance.
/// </summary>
public sealed class CategoryRepository : ICategoryRepository
{
    private const string SelectActiveCategoriesSql =
        "SELECT Id, Slug, Name, SortOrder " +
        "FROM dbo.Categories " +
        "WHERE IsActive = 1 " +
        "ORDER BY SortOrder, Name;";

    private readonly ISqlConnectionFactory _connectionFactory;

    public CategoryRepository(ISqlConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<IReadOnlyList<CategoryDto>> GetActiveCategoriesAsync(CancellationToken cancellationToken)
    {
        using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        var command = new CommandDefinition(
            SelectActiveCategoriesSql,
            cancellationToken: cancellationToken);

        var rows = await connection.QueryAsync<CategoryDto>(command);
        return rows.AsList();
    }
}
