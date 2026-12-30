namespace WorldPatch.Application.Users;

/// <summary>
/// Application service for external sign-in use cases. Finds an existing
/// local user linked to the external provider identity, or provisions a new
/// local user on first sign-in. Contains no HTTP/cookie concerns; those stay
/// in the Host's authentication event handlers.
/// </summary>
public interface IUserSignInService
{
    Task<UserDto> FindOrCreateUserAsync(
 string issuer,
 string subject,
        string displayName,
 CancellationToken cancellationToken);
}

public sealed class UserSignInService : IUserSignInService
{
    private readonly IUserRepository _repository;

    public UserSignInService(IUserRepository repository)
    {
 _repository = repository;
    }

    public async Task<UserDto> FindOrCreateUserAsync(
 string issuer,
        string subject,
 string displayName,
        CancellationToken cancellationToken)
    {
 if (string.IsNullOrWhiteSpace(issuer))
 {
     throw new ArgumentException("Issuer is required.", nameof(issuer));
 }

 if (string.IsNullOrWhiteSpace(subject))
 {
     throw new ArgumentException("Subject is required.", nameof(subject));
 }

        var existing = await _repository.FindByExternalLoginAsync(issuer, subject, cancellationToken);
        if (existing is not null)
        {
     return existing;
        }

 var safeDisplayName = string.IsNullOrWhiteSpace(displayName) ? "WorldPatch User" : displayName;

        return await _repository.CreateWithExternalLoginAsync(safeDisplayName, issuer, subject, cancellationToken);
    }
}
