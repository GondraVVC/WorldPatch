namespace WorldPatch.Application.Users;

/// <summary>
/// Data access for local user profiles and external login mappings.
/// Implemented by Infrastructure using Dapper. Never stores provider
/// passwords; only issuer/subject identity mappings.
/// </summary>
public interface IUserRepository
{
    /// <summary>
    /// Finds a local user linked to the given external provider issuer/subject,
    /// or null if no local account has been linked yet.
    /// </summary>
    Task<UserDto?> FindByExternalLoginAsync(string issuer, string subject, CancellationToken cancellationToken);

    /// <summary>
    /// Creates a new local user and links it to the given external login in a
    /// single transaction.
    /// </summary>
    Task<UserDto> CreateWithExternalLoginAsync(
 string displayName,
        string issuer,
        string subject,
        CancellationToken cancellationToken);
}
