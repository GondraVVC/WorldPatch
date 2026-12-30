using Dapper;
using WorldPatch.Application.Users;
using WorldPatch.Infrastructure.Data;

namespace WorldPatch.Infrastructure.Users;

/// <summary>
/// Dapper-based repository for Users and UserExternalLogins. Uses an
/// explicit transaction when creating a new user and linking its external
/// login, per the architecture guidance for multi-table writes.
/// </summary>
public sealed class UserRepository : IUserRepository
{
    private const string FindByExternalLoginSql =
 "SELECT u.Id, u.DisplayName, u.IsActive " +
 "FROM dbo.Users u " +
        "INNER JOIN dbo.UserExternalLogins l ON l.UserId = u.Id " +
        "WHERE l.Issuer = @Issuer AND l.Subject = @Subject;";

    private const string InsertUserSql =
        "INSERT INTO dbo.Users (Id, DisplayName, IsActive) " +
        "OUTPUT INSERTED.Id, INSERTED.DisplayName, INSERTED.IsActive " +
        "VALUES (@Id, @DisplayName, 1);";

    private const string InsertExternalLoginSql =
        "INSERT INTO dbo.UserExternalLogins (UserId, Issuer, Subject) " +
        "VALUES (@UserId, @Issuer, @Subject);";

    private readonly ISqlConnectionFactory _connectionFactory;

    public UserRepository(ISqlConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<UserDto?> FindByExternalLoginAsync(
 string issuer,
        string subject,
 CancellationToken cancellationToken)
    {
        using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        var command = new CommandDefinition(
     FindByExternalLoginSql,
     new { Issuer = issuer, Subject = subject },
     cancellationToken: cancellationToken);

        return await connection.QuerySingleOrDefaultAsync<UserDto>(command);
    }

    public async Task<UserDto> CreateWithExternalLoginAsync(
 string displayName,
        string issuer,
 string subject,
        CancellationToken cancellationToken)
    {
        using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
 using var transaction = connection.BeginTransaction();

        var userId = Guid.NewGuid();

        var insertUserCommand = new CommandDefinition(
     InsertUserSql,
     new { Id = userId, DisplayName = displayName },
     transaction,
     cancellationToken: cancellationToken);

        var created = await connection.QuerySingleAsync<UserDto>(insertUserCommand);

 var insertLoginCommand = new CommandDefinition(
     InsertExternalLoginSql,
     new { UserId = userId, Issuer = issuer, Subject = subject },
     transaction,
     cancellationToken: cancellationToken);

        await connection.ExecuteAsync(insertLoginCommand);

        transaction.Commit();

 return created;
    }
}
