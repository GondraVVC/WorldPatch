namespace WorldPatch.Application.Issues;

/// <summary>Thrown when an operation targets an issue id that does not exist.</summary>
public sealed class IssueNotFoundException : Exception
{
    public IssueNotFoundException(Guid issueId)
        : base($"Issue '{issueId}' was not found.")
    {
    }
}

/// <summary>Thrown when a user attempts to modify an issue they do not own.</summary>
public sealed class IssueOwnershipException : Exception
{
    public IssueOwnershipException()
        : base("Only the user who reported this issue may edit it.")
    {
    }
}

/// <summary>Thrown when an issue is no longer in an editable status (e.g. already moderated).</summary>
public sealed class IssueNotEditableException : Exception
{
    public IssueNotEditableException(string currentStatus)
        : base($"Issue cannot be edited while its publication status is '{currentStatus}'. Only PendingReview issues are editable.")
    {
    }
}

/// <summary>Thrown when an update uses a stale row version token.</summary>
public sealed class IssueConcurrencyException : Exception
{
    public IssueConcurrencyException()
        : base("Issue was modified by another operation. Refresh and retry with the latest row version.")
    {
    }
}

/// <summary>Thrown when a moderation state transition is invalid for the current issue status.</summary>
public sealed class IssueModerationConflictException : Exception
{
    public IssueModerationConflictException(string message)
        : base(message)
    {
    }
}

/// <summary>Thrown when an operation targets an issue flag id that does not exist.</summary>
public sealed class IssueFlagNotFoundException : Exception
{
    public IssueFlagNotFoundException(Guid flagId)
        : base($"Issue flag '{flagId}' was not found.")
    {
    }
}

/// <summary>Thrown when an uploaded image exceeds the maximum allowed size.</summary>
public sealed class IssueImageTooLargeException : Exception
{
    public IssueImageTooLargeException(int maxSizeBytes)
        : base($"Image exceeds the maximum allowed size of {maxSizeBytes} bytes.")
    {
    }
}

/// <summary>
/// Thrown when uploaded bytes do not genuinely decode as a supported image
/// format, regardless of the declared Content-Type (defends against
/// MIME-type spoofing).
/// </summary>
public sealed class IssueImageInvalidFormatException : Exception
{
    public IssueImageInvalidFormatException()
 : base("Uploaded file is not a valid JPEG, PNG, or WEBP image.")
    {
    }
}

/// <summary>Thrown when an issue has already reached the maximum number of attached images.</summary>
public sealed class IssueImageLimitExceededException : Exception
{
    public IssueImageLimitExceededException(int maxImages)
        : base($"Issue already has the maximum of {maxImages} images attached.")
    {
    }
}
