using Dapper;
using WorldPatch.Application.Issues;
using WorldPatch.Infrastructure.Data;

namespace WorldPatch.Infrastructure.Issues;

public sealed class IssueCommentRepository : IIssueCommentRepository
{
    private const string SelectPublishedByIssueIdSql =
        "SELECT Id, IssueId, UserId, Body, ModerationStatus, CreatedAtUtc " +
        "FROM dbo.IssueComments " +
        "WHERE IssueId = @IssueId AND ModerationStatus = @ModerationStatus " +
        "ORDER BY CreatedAtUtc ASC, Id ASC;";

    private const string InsertCommentSql =
        "INSERT INTO dbo.IssueComments (IssueId, UserId, Body, ModerationStatus) " +
        "OUTPUT INSERTED.Id, INSERTED.IssueId, INSERTED.UserId, INSERTED.Body, INSERTED.ModerationStatus, INSERTED.CreatedAtUtc " +
        "VALUES (@IssueId, @UserId, @Body, @ModerationStatus);";

    private readonly ISqlConnectionFactory _connectionFactory;

    public IssueCommentRepository(ISqlConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<IReadOnlyList<IssueCommentDto>> GetPublishedByIssueIdAsync(
        Guid issueId,
        CancellationToken cancellationToken)
    {
        using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        var command = new CommandDefinition(
            SelectPublishedByIssueIdSql,
            new
            {
                IssueId = issueId,
                ModerationStatus = IssueCommentModerationStatus.Published,
            },
            cancellationToken: cancellationToken);

        var results = await connection.QueryAsync<IssueCommentDto>(command);
        return results.ToList();
    }

    public async Task<IssueCommentDto> AddAsync(
        Guid issueId,
        Guid userId,
        string body,
        string moderationStatus,
        CancellationToken cancellationToken)
    {
        using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        var command = new CommandDefinition(
            InsertCommentSql,
            new
            {
                IssueId = issueId,
                UserId = userId,
                Body = body,
                ModerationStatus = moderationStatus,
            },
            cancellationToken: cancellationToken);

        return await connection.QuerySingleAsync<IssueCommentDto>(command);
    }
}
