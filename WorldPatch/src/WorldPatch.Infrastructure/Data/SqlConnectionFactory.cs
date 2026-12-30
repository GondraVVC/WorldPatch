using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;

namespace WorldPatch.Infrastructure.Data;

/// <summary>
/// Creates short-lived SQL Server connections for Dapper repositories.
/// Connections are opened by callers and disposed via <c>await using</c>.
/// </summary>
public interface ISqlConnectionFactory
{
    Task<IDbConnection> CreateOpenConnectionAsync(CancellationToken cancellationToken);
}

public sealed class SqlConnectionFactory : ISqlConnectionFactory
{
    private readonly string _connectionString;

    public SqlConnectionFactory(IOptions<SqlServerOptions> options)
    {
        _connectionString = options.Value.WorldPatch;
        if (string.IsNullOrWhiteSpace(_connectionString))
 {
     throw new InvalidOperationException(
         "Missing ConnectionStrings:WorldPatch configuration value.");
        }
    }

    public async Task<IDbConnection> CreateOpenConnectionAsync(CancellationToken cancellationToken)
    {
        var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        return connection;
    }
}
