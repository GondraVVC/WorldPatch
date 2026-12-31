namespace WorldPatch.Application.Issues;

/// <summary>
/// Moderation state for issue comments. Public reads only include
/// <see cref="Published"/> comments.
/// </summary>
public static class IssueCommentModerationStatus
{
    public const string PendingReview = "PendingReview";
    public const string Published = "Published";
    public const string Rejected = "Rejected";
    public const string Hidden = "Hidden";
}
