namespace WorldPatch.Application.Issues;

/// <summary>
/// Publication (moderation visibility) state. Only <see cref="Published"/>
/// issues are publicly readable. Kept as string constants so values map
/// directly to the NVARCHAR + CHECK constraint column in SQL.
/// </summary>
public static class IssuePublicationStatus
{
    public const string PendingReview = "PendingReview";
    public const string Published = "Published";
    public const string Rejected = "Rejected";
    public const string Hidden = "Hidden";
}
