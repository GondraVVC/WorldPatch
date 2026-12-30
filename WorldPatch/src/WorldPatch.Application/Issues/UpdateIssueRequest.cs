namespace WorldPatch.Application.Issues;

/// <summary>
/// Input for editing an existing issue. Only permitted while the issue is
/// still "Pending" and only by the user who originally reported it; both
/// rules are enforced server-side by <see cref="IIssueService"/>, never by
/// client-supplied flags.
/// </summary>
public sealed record UpdateIssueRequest(
    string Title,
    string Description,
    int CategoryId,
    decimal Latitude,
    decimal Longitude,
    byte[] RowVersion);
