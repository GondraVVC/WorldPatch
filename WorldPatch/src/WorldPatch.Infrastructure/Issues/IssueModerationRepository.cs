using Dapper;
using WorldPatch.Application.Issues;
using WorldPatch.Infrastructure.Data;

namespace WorldPatch.Infrastructure.Issues;

public sealed class IssueModerationRepository : IIssueModerationRepository
{
    private const string SelectPendingQueueSql =
        "SELECT Id, Title, Description, CategoryId, Latitude, Longitude, CreatedAtUtc " +
        "FROM dbo.Issues " +
        "WHERE PublicationStatus = @PendingReview " +
        "ORDER BY CreatedAtUtc ASC " +
        "OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;";

    private const string UpdatePublicationStatusSql =
        "UPDATE dbo.Issues " +
        "SET PublicationStatus = @NewStatus, UpdatedAtUtc = SYSUTCDATETIME() " +
        "WHERE Id = @IssueId AND PublicationStatus = @ExpectedCurrentStatus;";

    private const string InsertStatusHistorySql =
        "INSERT INTO dbo.IssueStatusHistory (IssueId, StatusType, OldValue, NewValue, Reason, ChangedByUserId) " +
        "VALUES (@IssueId, @StatusType, @OldValue, @NewValue, @Reason, @ChangedByUserId);";

    private const string InsertModerationActionSql =
        "INSERT INTO dbo.ModerationActions (IssueId, ModeratorUserId, Action, Reason) " +
        "VALUES (@IssueId, @ModeratorUserId, @Action, @Reason);";

    private readonly ISqlConnectionFactory _connectionFactory;

    public IssueModerationRepository(ISqlConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<IReadOnlyList<ModerationQueueItemDto>> GetPendingQueueAsync(
        int offset,
        int pageSize,
        CancellationToken cancellationToken)
    {
        using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        var command = new CommandDefinition(
            SelectPendingQueueSql,
            new
            {
                PendingReview = IssuePublicationStatus.PendingReview,
                Offset = offset,
                PageSize = pageSize,
            },
            cancellationToken: cancellationToken);

        var results = await connection.QueryAsync<ModerationQueueItemDto>(command);
        return results.ToList();
    }

    public async Task<bool> ApplyPublicationDecisionAsync(
        Guid issueId,
        Guid moderatorUserId,
        string expectedCurrentStatus,
        string newStatus,
        string action,
        string? reason,
        CancellationToken cancellationToken)
    {
        using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        using var transaction = connection.BeginTransaction();

        var updateCommand = new CommandDefinition(
            UpdatePublicationStatusSql,
            new
            {
                IssueId = issueId,
                ExpectedCurrentStatus = expectedCurrentStatus,
                NewStatus = newStatus,
            },
            transaction,
            cancellationToken: cancellationToken);

        var rowsAffected = await connection.ExecuteAsync(updateCommand);
        if (rowsAffected == 0)
        {
            transaction.Rollback();
            return false;
        }

        var historyCommand = new CommandDefinition(
            InsertStatusHistorySql,
            new
            {
                IssueId = issueId,
                StatusType = "Publication",
                OldValue = expectedCurrentStatus,
                NewValue = newStatus,
                Reason = reason,
                ChangedByUserId = moderatorUserId,
            },
            transaction,
            cancellationToken: cancellationToken);

        await connection.ExecuteAsync(historyCommand);

        var moderationCommand = new CommandDefinition(
            InsertModerationActionSql,
            new
            {
                IssueId = issueId,
                ModeratorUserId = moderatorUserId,
                Action = action,
                Reason = reason,
            },
            transaction,
            cancellationToken: cancellationToken);

        await connection.ExecuteAsync(moderationCommand);

        transaction.Commit();
        return true;
    }
}
