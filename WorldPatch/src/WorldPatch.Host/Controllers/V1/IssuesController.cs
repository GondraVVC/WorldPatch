using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using WorldPatch.Application.Issues;
using WorldPatch.Host.Security;

namespace WorldPatch.Host.Controllers.V1;

/// <summary>
/// Issue reporting endpoints. Creating and editing an issue requires an
/// authenticated local user; the acting user id is resolved server-side from
/// the "worldpatch:user_id" claim attached at sign-in, never trusted from
/// client input. New issues start as Pending and are not publicly
/// discoverable until moderated (see M3/M5). Editing is only permitted by
/// the reporting user while the issue remains Pending.
/// </summary>
[ApiController]
[Route("api/v1/issues")]
[Authorize]
public sealed class IssuesController : ControllerBase
{
    private readonly IIssueService _issueService;
    private readonly IIssueImageService _issueImageService;
    private readonly IIssueVoteService _issueVoteService;
    private readonly IIssueCommentService _issueCommentService;
    private readonly IIssueFollowerService _issueFollowerService;
    private readonly IIssueFlagService _issueFlagService;

    public IssuesController(
        IIssueService issueService,
        IIssueImageService issueImageService,
        IIssueVoteService issueVoteService,
        IIssueCommentService issueCommentService,
        IIssueFollowerService issueFollowerService,
        IIssueFlagService issueFlagService)
    {
        _issueService = issueService;
        _issueImageService = issueImageService;
        _issueVoteService = issueVoteService;
        _issueCommentService = issueCommentService;
        _issueFollowerService = issueFollowerService;
        _issueFlagService = issueFlagService;
    }

    /// <summary>
    /// Public discovery endpoint returning only published issues within a
    /// bounded viewport, with optional category and resolution filters.
    /// </summary>
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(typeof(IReadOnlyList<PublicIssueListItemDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IReadOnlyList<PublicIssueListItemDto>>> GetPublishedIssues(
        [FromQuery] decimal minLatitude,
        [FromQuery] decimal maxLatitude,
        [FromQuery] decimal minLongitude,
        [FromQuery] decimal maxLongitude,
        [FromQuery] int? categoryId,
        [FromQuery] string? resolutionStatus,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 25,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var issues = await _issueService.GetPublishedIssuesAsync(
                minLatitude,
                maxLatitude,
                minLongitude,
                maxLongitude,
                categoryId,
                resolutionStatus,
                page,
                pageSize,
                cancellationToken);

            return Ok(issues);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
    }

    /// <summary>
    /// Adds the authenticated user as a follower on a published issue.
    /// Idempotent: repeating the request keeps one follow relation.
    /// </summary>
    [HttpPost("{id:guid}/followers")]
    [EnableRateLimiting("IssueWrites")]
    [ValidateCookieAntiforgeryToken]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AddFollower(
        [FromRoute] Guid id,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        try
        {
            await _issueFollowerService.AddFollowerAsync(id, userId, cancellationToken);
            return NoContent();
        }
        catch (IssueNotFoundException)
        {
            return NotFound();
        }
    }

    /// <summary>
    /// Removes the authenticated user's follow from a published issue.
    /// Idempotent: repeating the request remains no-op.
    /// </summary>
    [HttpDelete("{id:guid}/followers")]
    [EnableRateLimiting("IssueWrites")]
    [ValidateCookieAntiforgeryToken]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RemoveFollower(
        [FromRoute] Guid id,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        try
        {
            await _issueFollowerService.RemoveFollowerAsync(id, userId, cancellationToken);
            return NoContent();
        }
        catch (IssueNotFoundException)
        {
            return NotFound();
        }
    }

    /// <summary>
    /// Adds an abuse report flag to a published issue.
    /// </summary>
    [HttpPost("{id:guid}/flags")]
    [EnableRateLimiting("IssueWrites")]
    [ValidateCookieAntiforgeryToken]
    [ProducesResponseType(typeof(IssueFlagDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IssueFlagDto>> AddFlag(
        [FromRoute] Guid id,
        [FromBody] CreateIssueFlagRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        try
        {
            var flag = await _issueFlagService.AddFlagAsync(id, userId, request, cancellationToken);
            return StatusCode(StatusCodes.Status201Created, flag);
        }
        catch (IssueNotFoundException)
        {
            return NotFound();
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
    }

    /// <summary>
    /// Returns published comments for a published issue.
    /// </summary>
    [HttpGet("{id:guid}/comments")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(IReadOnlyList<IssueCommentDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<IssueCommentDto>>> GetComments(
        [FromRoute] Guid id,
        CancellationToken cancellationToken)
    {
        try
        {
            var comments = await _issueCommentService.GetPublishedCommentsAsync(id, cancellationToken);
            return Ok(comments);
        }
        catch (IssueNotFoundException)
        {
            return NotFound();
        }
    }

    /// <summary>
    /// Adds a comment to a published issue on behalf of the authenticated user.
    /// </summary>
    [HttpPost("{id:guid}/comments")]
    [EnableRateLimiting("IssueWrites")]
    [ValidateCookieAntiforgeryToken]
    [ProducesResponseType(typeof(IssueCommentDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IssueCommentDto>> AddComment(
        [FromRoute] Guid id,
        [FromBody] CreateIssueCommentRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        try
        {
            var comment = await _issueCommentService.AddCommentAsync(id, userId, request, cancellationToken);
            return CreatedAtAction(nameof(GetComments), new { id }, comment);
        }
        catch (IssueNotFoundException)
        {
            return NotFound();
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
    }

    /// <summary>
    /// Adds the authenticated user's vote to a published issue.
    /// Idempotent: repeating the request keeps one vote.
    /// </summary>
    [HttpPost("{id:guid}/votes")]
    [EnableRateLimiting("IssueWrites")]
    [ValidateCookieAntiforgeryToken]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AddVote(
        [FromRoute] Guid id,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        try
        {
            await _issueVoteService.AddVoteAsync(id, userId, cancellationToken);
            return NoContent();
        }
        catch (IssueNotFoundException)
        {
            return NotFound();
        }
    }

    /// <summary>
    /// Removes the authenticated user's vote from a published issue.
    /// Idempotent: repeating the request remains no-op.
    /// </summary>
    [HttpDelete("{id:guid}/votes")]
    [EnableRateLimiting("IssueWrites")]
    [ValidateCookieAntiforgeryToken]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RemoveVote(
        [FromRoute] Guid id,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        try
        {
            await _issueVoteService.RemoveVoteAsync(id, userId, cancellationToken);
            return NoContent();
        }
        catch (IssueNotFoundException)
        {
            return NotFound();
        }
    }

    /// <summary>
    /// Public detail endpoint returning a published issue and its status
    /// transition history.
    /// </summary>
    [HttpGet("{id:guid}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(PublicIssueDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PublicIssueDetailDto>> GetPublishedIssueDetail(
        [FromRoute] Guid id,
        CancellationToken cancellationToken)
    {
        try
        {
            var detail = await _issueService.GetPublishedIssueDetailAsync(id, cancellationToken);
            return Ok(detail);
        }
        catch (IssueNotFoundException)
        {
            return NotFound();
        }
    }

    /// <summary>
    /// Reports a new issue on behalf of the authenticated user. Returns the
    /// created issue, which only the reporter can see until it is published.
    /// </summary>
    [HttpPost]
    [EnableRateLimiting("IssueWrites")]
    [ValidateCookieAntiforgeryToken]
    [ProducesResponseType(typeof(IssueDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IssueDto>> CreateIssue(
        [FromBody] CreateIssueRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var reportedByUserId))
        {
            return Unauthorized();
        }

        try
        {
            var issue = await _issueService.CreateIssueAsync(request, reportedByUserId, cancellationToken);
            return CreatedAtAction(nameof(CreateIssue), new { id = issue.Id }, issue);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
    }

    /// <summary>
    /// Edits an existing issue. Only the reporting user may edit, and only
    /// while the issue is still Pending; otherwise returns 403/409.
    /// </summary>
    [HttpPut("{id:guid}")]
    [EnableRateLimiting("IssueWrites")]
    [ValidateCookieAntiforgeryToken]
    [ProducesResponseType(typeof(IssueDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<IssueDto>> UpdateIssue(
        [FromRoute] Guid id,
        [FromBody] UpdateIssueRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var requestingUserId))
        {
            return Unauthorized();
        }

        try
        {
            var issue = await _issueService.UpdateIssueAsync(id, request, requestingUserId, cancellationToken);
            return Ok(issue);
        }
        catch (IssueNotFoundException)
        {
            return NotFound();
        }
        catch (IssueOwnershipException)
        {
            return Forbid();
        }
        catch (IssueNotEditableException ex)
        {
            return Conflict(ex.Message);
        }
        catch (IssueConcurrencyException ex)
        {
            return Conflict(ex.Message);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
    }

    private bool TryGetUserId(out Guid userId)
    {
        var claim = User.FindFirstValue("worldpatch:user_id");
        return Guid.TryParse(claim, out userId);
    }

    /// <summary>
    /// Attaches an uploaded image to an issue. Only the reporting user may
    /// upload, and only while the issue is still Pending. Uploaded bytes are
    /// validated, sanitized (metadata stripped), and downscaled server-side.
    /// </summary>
    [HttpPost("{id:guid}/images")]
    [EnableRateLimiting("IssueWrites")]
    [ValidateCookieAntiforgeryToken]
    [ProducesResponseType(typeof(IssueImageDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(IssueImageService.MaxUploadSizeBytes)]
    public async Task<ActionResult<IssueImageDto>> UploadImage(
        [FromRoute] Guid id,
        IFormFile file,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var requestingUserId))
        {
            return Unauthorized();
        }

        if (file is null || file.Length == 0)
        {
            return BadRequest("An image file is required.");
        }

        byte[] content;
        using (var memoryStream = new MemoryStream())
        {
            await file.CopyToAsync(memoryStream, cancellationToken);
            content = memoryStream.ToArray();
        }

        var request = new UploadIssueImageRequest(content, file.ContentType, file.FileName);

        try
        {
            var image = await _issueImageService.UploadImageAsync(id, request, requestingUserId, cancellationToken);
            return CreatedAtAction(nameof(GetImages), new { id }, image);
        }
        catch (IssueNotFoundException)
        {
            return NotFound();
        }
        catch (IssueOwnershipException)
        {
            return Forbid();
        }
        catch (IssueNotEditableException ex)
        {
            return Conflict(ex.Message);
        }
        catch (IssueImageTooLargeException ex)
        {
            return BadRequest(ex.Message);
        }
        catch (IssueImageInvalidFormatException ex)
        {
            return BadRequest(ex.Message);
        }
        catch (IssueImageLimitExceededException ex)
        {
            return Conflict(ex.Message);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
    }

    /// <summary>
    /// Lists the images attached to an issue, ordered by sort order.
    /// Published issue images are public; unpublished issue images are only
    /// visible to the reporting user.
    /// </summary>
    [HttpGet("{id:guid}/images")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(IReadOnlyList<IssueImageDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<IssueImageDto>>> GetImages(
        [FromRoute] Guid id,
        CancellationToken cancellationToken)
    {
        try
        {
            Guid? requestingUserId = null;
            if (TryGetUserId(out var userId))
            {
                requestingUserId = userId;
            }

            var images = await _issueImageService.GetImagesAsync(id, requestingUserId, cancellationToken);
            return Ok(images);
        }
        catch (IssueNotFoundException)
        {
            return NotFound();
        }
    }

    /// <summary>
    /// Returns nearby published issues to help detect potential duplicates.
    /// This endpoint is non-blocking guidance for the report flow.
    /// </summary>
    [HttpGet("nearby-suggestions")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(IReadOnlyList<NearbyIssueSuggestionDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IReadOnlyList<NearbyIssueSuggestionDto>>> GetNearbySuggestions(
        [FromQuery] decimal latitude,
        [FromQuery] decimal longitude,
        [FromQuery] int radiusMeters = 200,
        [FromQuery] int maxResults = 5,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var suggestions = await _issueService.GetNearbyPublishedSuggestionsAsync(
                latitude,
                longitude,
                radiusMeters,
                maxResults,
                cancellationToken);

            return Ok(suggestions);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
    }

    /// <summary>
    /// Returns sanitized image bytes for a specific issue image. Published
    /// issue images are public; unpublished issue images are only visible to
    /// the reporting user.
    /// </summary>
    [HttpGet("{issueId:guid}/images/{imageId:guid}/content")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetImageContent(
        [FromRoute] Guid issueId,
        [FromRoute] Guid imageId,
        CancellationToken cancellationToken)
    {
        try
        {
            Guid? requestingUserId = null;
            if (TryGetUserId(out var userId))
            {
                requestingUserId = userId;
            }

            var image = await _issueImageService.GetImageContentAsync(issueId, imageId, requestingUserId, cancellationToken);
            return File(image.Content, image.ContentType);
        }
        catch (IssueNotFoundException)
        {
            return NotFound();
        }
    }
}
