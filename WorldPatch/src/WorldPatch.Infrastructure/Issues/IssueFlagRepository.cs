using Dapper;
using WorldPatch.Application.Issues;
using WorldPatch.Infrastructure.Data;

namespace WorldPatch.Infrastructure.Issues;

public sealed class IssueFlagRepository : IIssueFlagRepository
{
    private const string InsertFlagSql =
        "INSERT INTO dbo.IssueFlags (IssueId, ReporterUserId, Reason, ReviewStatus) " +
        "OUTPUT INSERTED.Id, INSERTED.IssueId, INSERTED.ReporterUserId, INSERTED.Reason, INSERTED.ReviewStatus, INSERTED.CreatedAtUtc " +
        "VALUES (@IssueId, @ReporterUserId, @Reason, @ReviewStatus);";

    private readonly ISqlConnectionFactory _connectionFactory;

    public IssueFlagRepository(ISqlConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<IssueFlagDto> AddAsync(
        Guid issueId,
        Guid reporterUserId,
        string reason,
        string reviewStatus,
        CancellationToken cancellationToken)
    {
        using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        var command = new CommandDefinition(
            InsertFlagSql,
            new
            {
                IssueId = issueId,
                ReporterUserId = reporterUserId,
                Reason = reason,
                ReviewStatus = reviewStatus,
            },
            cancellationToken: cancellationToken);

        return await connection.QuerySingleAsync<IssueFlagDto>(command);
    }
}
