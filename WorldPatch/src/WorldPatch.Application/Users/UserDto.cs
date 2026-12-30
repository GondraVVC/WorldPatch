namespace WorldPatch.Application.Users;

/// <summary>
/// Public, privacy-safe representation of a local user profile.
/// </summary>
public sealed record UserDto(Guid Id, string DisplayName, bool IsActive);
