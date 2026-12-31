using Dapper;
using WorldPatch.Application.Issues;
using WorldPatch.Infrastructure.Data;

namespace WorldPatch.Infrastructure.Issues;

/// <summary>
/// Dapper repository for idempotent issue vote writes.
/// </summary>
public sealed class IssueVoteRepository : IIssueVoteRepository
{
    private const string AddVoteSql =
        "IF NOT EXISTS (SELECT 1 FROM dbo.IssueVotes WHERE IssueId = @IssueId AND UserId = @UserId) " +
        "BEGIN INSERT INTO dbo.IssueVotes (IssueId, UserId) VALUES (@IssueId, @UserId); END";

    private const string RemoveVoteSql =
        "DELETE FROM dbo.IssueVotes WHERE IssueId = @IssueId AND UserId = @UserId;";

    private readonly ISqlConnectionFactory _connectionFactory;

    public IssueVoteRepository(ISqlConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task AddVoteAsync(Guid issueId, Guid userId, CancellationToken cancellationToken)
    {
        using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        var command = new CommandDefinition(
            AddVoteSql,
            new { IssueId = issueId, UserId = userId },
            cancellationToken: cancellationToken);

        await connection.ExecuteAsync(command);
    }

    public async Task RemoveVoteAsync(Guid issueId, Guid userId, CancellationToken cancellationToken)
    {
        using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        var command = new CommandDefinition(
            RemoveVoteSql,
            new { IssueId = issueId, UserId = userId },
            cancellationToken: cancellationToken);

        await connection.ExecuteAsync(command);
    }
}
