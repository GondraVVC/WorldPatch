namespace WorldPatch.Application.Issues;

/// <summary>
/// Optional decision metadata for moderation actions.
/// Reject/Hide require a non-empty reason.
/// </summary>
public sealed record ModerationDecisionRequest(string? Reason);
