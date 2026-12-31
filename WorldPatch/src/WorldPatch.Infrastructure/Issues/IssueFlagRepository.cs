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

    private const string SelectPendingQueueSql =
        "SELECT f.Id, f.IssueId, i.Title AS IssueTitle, f.Reason, f.CreatedAtUtc " +
        "FROM dbo.IssueFlags f " +
        "INNER JOIN dbo.Issues i ON i.Id = f.IssueId " +
        "WHERE f.ReviewStatus = @PendingReview " +
        "AND i.PublicationStatus = @Published " +
        "ORDER BY f.CreatedAtUtc ASC " +
        "OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;";

    private const string SelectModerationStateSql =
        "SELECT f.Id, f.ReviewStatus, i.PublicationStatus AS IssuePublicationStatus " +
        "FROM dbo.IssueFlags f " +
        "INNER JOIN dbo.Issues i ON i.Id = f.IssueId " +
        "WHERE f.Id = @FlagId;";

    private const string UpdateReviewStatusSql =
        "UPDATE f " +
        "SET f.ReviewStatus = @NewStatus " +
        "FROM dbo.IssueFlags f " +
        "INNER JOIN dbo.Issues i ON i.Id = f.IssueId " +
        "WHERE f.Id = @FlagId " +
        "AND f.ReviewStatus = @ExpectedCurrentStatus " +
        "AND i.PublicationStatus = @Published;";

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

    public async Task<IReadOnlyList<ModerationIssueFlagQueueItemDto>> GetPendingQueueAsync(
        int offset,
        int pageSize,
        CancellationToken cancellationToken)
    {
        using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        var command = new CommandDefinition(
            SelectPendingQueueSql,
            new
            {
                PendingReview = IssueFlagReviewStatus.PendingReview,
                Published = IssuePublicationStatus.Published,
                Offset = offset,
                PageSize = pageSize,
            },
            cancellationToken: cancellationToken);

        var flags = await connection.QueryAsync<ModerationIssueFlagQueueItemDto>(command);
        return flags.ToList();
    }

    public async Task<IssueFlagModerationStateDto?> GetModerationStateAsync(
        Guid flagId,
        CancellationToken cancellationToken)
    {
        using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        var command = new CommandDefinition(
            SelectModerationStateSql,
            new { FlagId = flagId },
            cancellationToken: cancellationToken);

        return await connection.QuerySingleOrDefaultAsync<IssueFlagModerationStateDto>(command);
    }

    public async Task<bool> ApplyReviewDecisionAsync(
        Guid flagId,
        string expectedCurrentStatus,
        string newStatus,
        CancellationToken cancellationToken)
    {
        using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        var command = new CommandDefinition(
            UpdateReviewStatusSql,
            new
            {
                FlagId = flagId,
                ExpectedCurrentStatus = expectedCurrentStatus,
                NewStatus = newStatus,
                Published = IssuePublicationStatus.Published,
            },
            cancellationToken: cancellationToken);

        var rowsAffected = await connection.ExecuteAsync(command);
        return rowsAffected > 0;
    }
}
