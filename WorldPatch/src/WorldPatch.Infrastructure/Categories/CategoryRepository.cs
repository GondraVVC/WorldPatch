using Dapper;
using Microsoft.Data.SqlClient;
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

    private const string SelectAllCategoriesSql =
        "SELECT Id, Slug, Name, SortOrder, IsActive " +
        "FROM dbo.Categories " +
        "ORDER BY SortOrder, Name;";

    private const string CreateCategorySql =
        "INSERT INTO dbo.Categories (Slug, Name, IsActive, SortOrder) " +
        "OUTPUT INSERTED.Id, INSERTED.Slug, INSERTED.Name, INSERTED.SortOrder, INSERTED.IsActive " +
        "VALUES (@Slug, @Name, @IsActive, @SortOrder);";

    private const string UpdateCategorySql =
        "UPDATE dbo.Categories " +
        "SET Slug = @Slug, Name = @Name, SortOrder = @SortOrder, IsActive = @IsActive " +
        "OUTPUT INSERTED.Id, INSERTED.Slug, INSERTED.Name, INSERTED.SortOrder, INSERTED.IsActive " +
        "WHERE Id = @Id;";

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

    public async Task<IReadOnlyList<AdminCategoryDto>> GetAllAsync(CancellationToken cancellationToken)
    {
        using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        var command = new CommandDefinition(
            SelectAllCategoriesSql,
            cancellationToken: cancellationToken);

        var rows = await connection.QueryAsync<AdminCategoryDto>(command);
        return rows.AsList();
    }

    public async Task<AdminCategoryDto> CreateAsync(CreateCategoryRequest request, CancellationToken cancellationToken)
    {
        using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        var command = new CommandDefinition(
            CreateCategorySql,
            new
            {
                request.Slug,
                request.Name,
                request.IsActive,
                request.SortOrder,
            },
            cancellationToken: cancellationToken);

        try
        {
            return await connection.QuerySingleAsync<AdminCategoryDto>(command);
        }
        catch (SqlException ex) when (ex.Number is 2601 or 2627)
        {
            throw new CategorySlugConflictException(request.Slug);
        }
    }

    public async Task<AdminCategoryDto?> UpdateAsync(int categoryId, UpdateCategoryRequest request, CancellationToken cancellationToken)
    {
        using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        var command = new CommandDefinition(
            UpdateCategorySql,
            new
            {
                Id = categoryId,
                request.Slug,
                request.Name,
                request.SortOrder,
                request.IsActive,
            },
            cancellationToken: cancellationToken);

        try
        {
            return await connection.QuerySingleOrDefaultAsync<AdminCategoryDto>(command);
        }
        catch (SqlException ex) when (ex.Number is 2601 or 2627)
        {
            throw new CategorySlugConflictException(request.Slug);
        }
    }
}
