namespace WorldPatch.Application.Issues;

/// <summary>
/// Real-world resolution state, tracked independently of publication.
/// Never inferred from votes; transitions require authorization and evidence.
/// </summary>
public static class IssueResolutionStatus
{
    public const string Open = "Open";
    public const string Acknowledged = "Acknowledged";
    public const string InProgress = "InProgress";
    public const string Resolved = "Resolved";
    public const string Reopened = "Reopened";
}
