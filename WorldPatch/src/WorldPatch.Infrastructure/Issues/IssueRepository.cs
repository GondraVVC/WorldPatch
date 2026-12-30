using Dapper;
using WorldPatch.Application.Issues;
using WorldPatch.Infrastructure.Data;

namespace WorldPatch.Infrastructure.Issues;

/// <summary>
/// Dapper-based repository for Issues. Uses parameterized SQL and an
/// explicit transaction when creating an issue, since the initial status
/// history row must be written atomically with the issue itself (per the
/// architecture guidance for multi-table writes).
/// </summary>
public sealed class IssueRepository : IIssueRepository
{
    private const string InsertIssueSql =
 "INSERT INTO dbo.Issues (Id, Title, Description, CategoryId, ReportedByUserId, Latitude, Longitude) " +
 "OUTPUT INSERTED.Id, INSERTED.Title, INSERTED.Description, INSERTED.CategoryId, " +
 "INSERTED.ReportedByUserId, INSERTED.Latitude, INSERTED.Longitude, " +
        "       INSERTED.PublicationStatus, INSERTED.ResolutionStatus, INSERTED.CreatedAtUtc, INSERTED.UpdatedAtUtc, INSERTED.RowVersion " +
 "VALUES (@Id, @Title, @Description, @CategoryId, @ReportedByUserId, @Latitude, @Longitude);";

    private const string InsertStatusHistorySql =
        "INSERT INTO dbo.IssueStatusHistory (IssueId, StatusType, OldValue, NewValue, Reason, ChangedByUserId) " +
        "VALUES (@IssueId, @StatusType, @OldValue, @NewValue, @Reason, @ChangedByUserId);";

    private const string SelectByIdSql =
        "SELECT Id, Title, Description, CategoryId, ReportedByUserId, Latitude, Longitude, " +
        "PublicationStatus, ResolutionStatus, CreatedAtUtc, UpdatedAtUtc, RowVersion " +
 "FROM dbo.Issues " +
        "WHERE Id = @Id;";

    private const string UpdateIssueSql =
 "UPDATE dbo.Issues " +
 "SET Title = @Title, Description = @Description, CategoryId = @CategoryId, " +
 "    Latitude = @Latitude, Longitude = @Longitude, UpdatedAtUtc = SYSUTCDATETIME() " +
 "OUTPUT INSERTED.Id, INSERTED.Title, INSERTED.Description, INSERTED.CategoryId, " +
        "       INSERTED.ReportedByUserId, INSERTED.Latitude, INSERTED.Longitude, " +
 "       INSERTED.PublicationStatus, INSERTED.ResolutionStatus, INSERTED.CreatedAtUtc, INSERTED.UpdatedAtUtc, INSERTED.RowVersion " +
        "WHERE Id = @Id AND RowVersion = @ExpectedRowVersion;";

    private readonly ISqlConnectionFactory _connectionFactory;

    public IssueRepository(ISqlConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<IssueDto> CreateAsync(
 string title,
        string description,
        int categoryId,
 Guid reportedByUserId,
        decimal latitude,
        decimal longitude,
        CancellationToken cancellationToken)
    {
 using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        using var transaction = connection.BeginTransaction();

        var issueId = Guid.NewGuid();

 var insertIssueCommand = new CommandDefinition(
            InsertIssueSql,
     new
     {
  Id = issueId,
         Title = title,
  Description = description,
         CategoryId = categoryId,
         ReportedByUserId = reportedByUserId,
  Latitude = latitude,
         Longitude = longitude,
     },
     transaction,
     cancellationToken: cancellationToken);

        var created = await connection.QuerySingleAsync<IssueDto>(insertIssueCommand);

        var insertHistoryCommand = new CommandDefinition(
     InsertStatusHistorySql,
     new
     {
  IssueId = issueId,
  StatusType = "Publication",
  OldValue = (string?)null,
  NewValue = created.PublicationStatus,
  Reason = (string?)null,
  ChangedByUserId = reportedByUserId,
     },
     transaction,
     cancellationToken: cancellationToken);

        await connection.ExecuteAsync(insertHistoryCommand);

        transaction.Commit();

        return created;
    }

    public async Task<IssueDto?> GetByIdAsync(Guid issueId, CancellationToken cancellationToken)
    {
 using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);

 var command = new CommandDefinition(
     SelectByIdSql,
     new { Id = issueId },
     cancellationToken: cancellationToken);

        return await connection.QuerySingleOrDefaultAsync<IssueDto>(command);
    }

    public async Task<IssueDto?> UpdateAsync(
        Guid issueId,
        string title,
 string description,
        int categoryId,
        decimal latitude,
        decimal longitude,
        byte[] expectedRowVersion,
        CancellationToken cancellationToken)
    {
        using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        var command = new CommandDefinition(
     UpdateIssueSql,
     new
     {
         Id = issueId,
  Title = title,
         Description = description,
  CategoryId = categoryId,
  Latitude = latitude,
         Longitude = longitude,
         ExpectedRowVersion = expectedRowVersion,
     },
            cancellationToken: cancellationToken);

 return await connection.QuerySingleOrDefaultAsync<IssueDto>(command);
    }
}
