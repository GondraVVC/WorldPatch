namespace WorldPatch.Domain.Entities;

/// <summary>
/// Represents a local WorldPatch user profile. Authentication is delegated
/// to external OIDC providers (Google, Microsoft); no passwords are stored
/// here. Linked via <see cref="UserExternalLogin"/> issuer/subject pairs.
/// </summary>
public sealed class User
{
    public Guid Id { get; init; }
    public string DisplayName { get; init; } = string.Empty;
    public DateTime CreatedAtUtc { get; init; }
    public bool IsActive { get; init; }
}

/// <summary>
/// Maps an external identity provider's issuer/subject pair to a local user.
/// </summary>
public sealed class UserExternalLogin
{
    public Guid UserId { get; init; }
    public string Issuer { get; init; } = string.Empty;
    public string Subject { get; init; } = string.Empty;
}
