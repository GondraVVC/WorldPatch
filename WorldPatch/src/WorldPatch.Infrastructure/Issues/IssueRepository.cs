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
 "INSERT INTO dbo.Issues (Id, Title, Description, CategoryId, ReportedByUserId, Latitude, Longitude, Location) " +
 "OUTPUT INSERTED.Id, INSERTED.Title, INSERTED.Description, INSERTED.CategoryId, " +
 "INSERTED.ReportedByUserId, INSERTED.Latitude, INSERTED.Longitude, " +
        "       INSERTED.PublicationStatus, INSERTED.ResolutionStatus, INSERTED.CreatedAtUtc, INSERTED.UpdatedAtUtc, INSERTED.RowVersion " +
 "VALUES (@Id, @Title, @Description, @CategoryId, @ReportedByUserId, @Latitude, @Longitude, geography::Point(CAST(@Latitude AS float), CAST(@Longitude AS float), 4326));";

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
 "    Latitude = @Latitude, Longitude = @Longitude, " +
 "    Location = geography::Point(CAST(@Latitude AS float), CAST(@Longitude AS float), 4326), " +
 "    UpdatedAtUtc = SYSUTCDATETIME() " +
 "OUTPUT INSERTED.Id, INSERTED.Title, INSERTED.Description, INSERTED.CategoryId, " +
        "       INSERTED.ReportedByUserId, INSERTED.Latitude, INSERTED.Longitude, " +
 "       INSERTED.PublicationStatus, INSERTED.ResolutionStatus, INSERTED.CreatedAtUtc, INSERTED.UpdatedAtUtc, INSERTED.RowVersion " +
        "WHERE Id = @Id AND RowVersion = @ExpectedRowVersion;";

    private const string SelectNearbyPublishedSql =
        "SELECT TOP (@MaxResults) " +
        "    Id, " +
        "    Title, " +
        "    CategoryId, " +
        "    Latitude, " +
        "    Longitude, " +
        "    Location.STDistance(geography::Point(CAST(@Latitude AS float), CAST(@Longitude AS float), 4326)) AS DistanceMeters, " +
        "    CreatedAtUtc " +
        "FROM dbo.Issues " +
        "WHERE PublicationStatus = @PublishedStatus " +
        "  AND Location.STDistance(geography::Point(CAST(@Latitude AS float), CAST(@Longitude AS float), 4326)) <= @RadiusMeters " +
        "ORDER BY DistanceMeters ASC, CreatedAtUtc DESC;";

    private const string SelectPublishedInBoundsSql =
        "SELECT " +
        "    Id, " +
        "    Title, " +
        "    CategoryId, " +
        "    Latitude, " +
        "    Longitude, " +
        "    ResolutionStatus, " +
        "    CreatedAtUtc, " +
        "    UpdatedAtUtc " +
        "FROM dbo.Issues " +
        "WHERE PublicationStatus = @PublishedStatus " +
        "  AND Latitude BETWEEN @MinLatitude AND @MaxLatitude " +
        "  AND Longitude BETWEEN @MinLongitude AND @MaxLongitude " +
        "  AND (@CategoryId IS NULL OR CategoryId = @CategoryId) " +
        "  AND (@ResolutionStatus IS NULL OR ResolutionStatus = @ResolutionStatus) " +
        "ORDER BY CreatedAtUtc DESC " +
        "OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;";

    private const string SelectStatusHistorySql =
        "SELECT " +
        "    StatusType, " +
        "    OldValue, " +
        "    NewValue, " +
        "    Reason, " +
        "    ChangedAtUtc " +
        "FROM dbo.IssueStatusHistory " +
        "WHERE IssueId = @IssueId " +
        "ORDER BY ChangedAtUtc DESC, Id DESC;";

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

    public async Task<IReadOnlyList<NearbyIssueSuggestionDto>> GetNearbyPublishedAsync(
        decimal latitude,
        decimal longitude,
        int radiusMeters,
        int maxResults,
        CancellationToken cancellationToken)
    {
        using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        var command = new CommandDefinition(
            SelectNearbyPublishedSql,
            new
            {
                Latitude = latitude,
                Longitude = longitude,
                RadiusMeters = radiusMeters,
                MaxResults = maxResults,
                PublishedStatus = IssuePublicationStatus.Published,
            },
            cancellationToken: cancellationToken);

        var results = await connection.QueryAsync<NearbyIssueSuggestionDto>(command);
        return results.ToList();
    }

    public async Task<IReadOnlyList<PublicIssueListItemDto>> GetPublishedInBoundsAsync(
        decimal minLatitude,
        decimal maxLatitude,
        decimal minLongitude,
        decimal maxLongitude,
        int? categoryId,
        string? resolutionStatus,
        int offset,
        int pageSize,
        CancellationToken cancellationToken)
    {
        using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        var command = new CommandDefinition(
            SelectPublishedInBoundsSql,
            new
            {
                PublishedStatus = IssuePublicationStatus.Published,
                MinLatitude = minLatitude,
                MaxLatitude = maxLatitude,
                MinLongitude = minLongitude,
                MaxLongitude = maxLongitude,
                CategoryId = categoryId,
                ResolutionStatus = resolutionStatus,
                Offset = offset,
                PageSize = pageSize,
            },
            cancellationToken: cancellationToken);

        var results = await connection.QueryAsync<PublicIssueListItemDto>(command);
        return results.ToList();
    }

    public async Task<IReadOnlyList<IssueStatusHistoryItemDto>> GetStatusHistoryAsync(
        Guid issueId,
        CancellationToken cancellationToken)
    {
        using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        var command = new CommandDefinition(
            SelectStatusHistorySql,
            new { IssueId = issueId },
            cancellationToken: cancellationToken);

        var results = await connection.QueryAsync<IssueStatusHistoryItemDto>(command);
        return results.ToList();
    }
}
