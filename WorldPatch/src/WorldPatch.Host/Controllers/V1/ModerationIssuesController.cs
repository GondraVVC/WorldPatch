using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using WorldPatch.Application.Issues;
using WorldPatch.Host.Security;

namespace WorldPatch.Host.Controllers.V1;

[ApiController]
[Route("api/v1/moderation/issues")]
[Authorize(Roles = "Moderator,Administrator")]
public sealed class ModerationIssuesController : ControllerBase
{
    private readonly IIssueModerationService _moderationService;

    public ModerationIssuesController(IIssueModerationService moderationService)
    {
        _moderationService = moderationService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<ModerationQueueItemDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IReadOnlyList<ModerationQueueItemDto>>> GetPendingQueue(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 25,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var queue = await _moderationService.GetPendingQueueAsync(page, pageSize, cancellationToken);
            return Ok(queue);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
    }

    [HttpPost("{id:guid}/approve")]
    [EnableRateLimiting("IssueWrites")]
    [ValidateCookieAntiforgeryToken]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Approve(
        [FromRoute] Guid id,
        [FromBody] ModerationDecisionRequest? request,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var moderatorUserId))
        {
            return Forbid();
        }

        try
        {
            await _moderationService.ApproveAsync(id, moderatorUserId, request?.Reason, cancellationToken);
            return NoContent();
        }
        catch (IssueNotFoundException)
        {
            return NotFound();
        }
        catch (IssueModerationConflictException ex)
        {
            return Conflict(ex.Message);
        }
    }

    [HttpPost("{id:guid}/reject")]
    [EnableRateLimiting("IssueWrites")]
    [ValidateCookieAntiforgeryToken]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Reject(
        [FromRoute] Guid id,
        [FromBody] ModerationDecisionRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var moderatorUserId))
        {
            return Forbid();
        }

        try
        {
            await _moderationService.RejectAsync(id, moderatorUserId, request.Reason ?? string.Empty, cancellationToken);
            return NoContent();
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
        catch (IssueNotFoundException)
        {
            return NotFound();
        }
        catch (IssueModerationConflictException ex)
        {
            return Conflict(ex.Message);
        }
    }

    [HttpPost("{id:guid}/hide")]
    [EnableRateLimiting("IssueWrites")]
    [ValidateCookieAntiforgeryToken]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Hide(
        [FromRoute] Guid id,
        [FromBody] ModerationDecisionRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var moderatorUserId))
        {
            return Forbid();
        }

        try
        {
            await _moderationService.HideAsync(id, moderatorUserId, request.Reason ?? string.Empty, cancellationToken);
            return NoContent();
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
        catch (IssueNotFoundException)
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
