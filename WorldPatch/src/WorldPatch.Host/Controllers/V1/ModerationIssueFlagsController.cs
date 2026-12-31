using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using WorldPatch.Application.Issues;
using WorldPatch.Host.Security;

namespace WorldPatch.Host.Controllers.V1;

[ApiController]
[Route("api/v1/moderation/issues/flags")]
[Authorize(Roles = "Moderator,Administrator")]
public sealed class ModerationIssueFlagsController : ControllerBase
{
    private readonly IIssueFlagService _issueFlagService;

    public ModerationIssueFlagsController(IIssueFlagService issueFlagService)
    {
        _issueFlagService = issueFlagService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<ModerationIssueFlagQueueItemDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IReadOnlyList<ModerationIssueFlagQueueItemDto>>> GetPendingFlags(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 25,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var flags = await _issueFlagService.GetPendingQueueAsync(page, pageSize, cancellationToken);
            return Ok(flags);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
    }

    [HttpPost("{id:guid}/reviewed")]
    [EnableRateLimiting("IssueWrites")]
    [ValidateCookieAntiforgeryToken]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> MarkReviewed(
        [FromRoute] Guid id,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var moderatorUserId))
        {
            return Forbid();
        }

        try
        {
            await _issueFlagService.MarkReviewedAsync(id, moderatorUserId, cancellationToken);
            return NoContent();
        }
        catch (IssueFlagNotFoundException)
        {
            return NotFound();
        }
        catch (IssueModerationConflictException ex)
        {
            return Conflict(ex.Message);
        }
    }

    [HttpPost("{id:guid}/rejected")]
    [EnableRateLimiting("IssueWrites")]
    [ValidateCookieAntiforgeryToken]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> MarkRejected(
        [FromRoute] Guid id,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var moderatorUserId))
        {
            return Forbid();
        }

        try
        {
            await _issueFlagService.MarkRejectedAsync(id, moderatorUserId, cancellationToken);
            return NoContent();
        }
        catch (IssueFlagNotFoundException)
        {
            return NotFound();
        }
        catch (IssueModerationConflictException ex)
        {
            return Conflict(ex.Message);
        }
    }

    private bool TryGetUserId(out Guid userId)
    {
        var claim = User.FindFirstValue("worldpatch:user_id");
        return Guid.TryParse(claim, out userId);
    }
}
