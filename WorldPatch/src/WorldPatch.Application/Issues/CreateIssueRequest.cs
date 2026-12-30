namespace WorldPatch.Application.Issues;

/// <summary>
/// Input for reporting a new issue. <see cref="CreateIssueRequest"/> never
/// carries a reporting user id; that is resolved server-side from the
/// authenticated principal's claim, never trusted from client input.
/// </summary>
public sealed record CreateIssueRequest(
    string Title,
    string Description,
    int CategoryId,
    decimal Latitude,
    decimal Longitude);
