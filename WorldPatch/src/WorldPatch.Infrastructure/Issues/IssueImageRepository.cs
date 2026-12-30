using Dapper;
using WorldPatch.Application.Issues;
using WorldPatch.Infrastructure.Data;

namespace WorldPatch.Infrastructure.Issues;

/// <summary>
/// Dapper-based repository for IssueImages.
/// </summary>
public sealed class IssueImageRepository : IIssueImageRepository
{
    private const string CountByIssueIdSql =
        "SELECT COUNT(*) FROM dbo.IssueImages WHERE IssueId = @IssueId;";

    private const string InsertSql =
        "INSERT INTO dbo.IssueImages (Id, IssueId, StorageKey, ContentType, FileSizeBytes, SortOrder) " +
        "OUTPUT INSERTED.Id, INSERTED.IssueId, INSERTED.StorageKey, INSERTED.ContentType, " +
        "INSERTED.FileSizeBytes, INSERTED.SortOrder, INSERTED.CreatedAtUtc " +
        "VALUES (@Id, @IssueId, @StorageKey, @ContentType, @FileSizeBytes, " +
 "        (SELECT ISNULL(MAX(SortOrder), -1) + 1 FROM dbo.IssueImages WHERE IssueId = @IssueId));";

    private const string SelectByIssueIdSql =
        "SELECT Id, IssueId, StorageKey, ContentType, FileSizeBytes, SortOrder, CreatedAtUtc " +
 "FROM dbo.IssueImages " +
        "WHERE IssueId = @IssueId " +
        "ORDER BY SortOrder;";

    private const string SelectByIdSql =
        "SELECT Id, IssueId, StorageKey, ContentType, FileSizeBytes, SortOrder, CreatedAtUtc " +
        "FROM dbo.IssueImages " +
        "WHERE Id = @Id;";

    private readonly ISqlConnectionFactory _connectionFactory;

    public IssueImageRepository(ISqlConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<int> CountByIssueIdAsync(Guid issueId, CancellationToken cancellationToken)
    {
        using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        var command = new CommandDefinition(
     CountByIssueIdSql,
     new { IssueId = issueId },
     cancellationToken: cancellationToken);

        return await connection.QuerySingleAsync<int>(command);
    }

    public async Task<IssueImageRecord> AddAsync(
        Guid issueId,
        string storageKey,
        string contentType,
        int fileSizeBytes,
        CancellationToken cancellationToken)
    {
        using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        var command = new CommandDefinition(
     InsertSql,
            new
     {
  Id = Guid.NewGuid(),
         IssueId = issueId,
         StorageKey = storageKey,
         ContentType = contentType,
         FileSizeBytes = fileSizeBytes,
     },
     cancellationToken: cancellationToken);

        return await connection.QuerySingleAsync<IssueImageRecord>(command);
    }

    public async Task<IReadOnlyList<IssueImageRecord>> GetByIssueIdAsync(
        Guid issueId,
 CancellationToken cancellationToken)
    {
        using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        var command = new CommandDefinition(
     SelectByIssueIdSql,
     new { IssueId = issueId },
     cancellationToken: cancellationToken);

        var results = await connection.QueryAsync<IssueImageRecord>(command);
        return results.ToList();
    }

    public async Task<IssueImageRecord?> GetByIdAsync(Guid imageId, CancellationToken cancellationToken)
    {
        using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        var command = new CommandDefinition(
            SelectByIdSql,
            new { Id = imageId },
            cancellationToken: cancellationToken);

        return await connection.QuerySingleOrDefaultAsync<IssueImageRecord>(command);
    }
}
