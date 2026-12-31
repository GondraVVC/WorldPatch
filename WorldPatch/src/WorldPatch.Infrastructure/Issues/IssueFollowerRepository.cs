using Dapper;
using WorldPatch.Application.Issues;
using WorldPatch.Infrastructure.Data;

namespace WorldPatch.Infrastructure.Issues;

public sealed class IssueFollowerRepository : IIssueFollowerRepository
{
    private const string AddFollowerSql =
        "IF NOT EXISTS (SELECT 1 FROM dbo.IssueFollowers WHERE IssueId = @IssueId AND UserId = @UserId) " +
        "BEGIN INSERT INTO dbo.IssueFollowers (IssueId, UserId) VALUES (@IssueId, @UserId); END";

    private const string RemoveFollowerSql =
        "DELETE FROM dbo.IssueFollowers WHERE IssueId = @IssueId AND UserId = @UserId;";

    private readonly ISqlConnectionFactory _connectionFactory;

    public IssueFollowerRepository(ISqlConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task AddFollowerAsync(Guid issueId, Guid userId, CancellationToken cancellationToken)
    {
        using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        var command = new CommandDefinition(
            AddFollowerSql,
            new { IssueId = issueId, UserId = userId },
            cancellationToken: cancellationToken);

        await connection.ExecuteAsync(command);
    }

    public async Task RemoveFollowerAsync(Guid issueId, Guid userId, CancellationToken cancellationToken)
    {
        using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        var command = new CommandDefinition(
            RemoveFollowerSql,
            new { IssueId = issueId, UserId = userId },
            cancellationToken: cancellationToken);

        await connection.ExecuteAsync(command);
    }
}
