using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WorldPatch.Application.Issues;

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

    public IssuesController(IIssueService issueService, IIssueImageService issueImageService)
    {
        _issueService = issueService;
        _issueImageService = issueImageService;
    }

    /// <summary>
    /// Reports a new issue on behalf of the authenticated user. Returns the
    /// created issue, which only the reporter can see until it is published.
    /// </summary>
    [HttpPost]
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
    [ProducesResponseType(typeof(IssueImageDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [RequestSizeLimit(IssueImageService.MaxUploadSizeBytes)]
    public async Task<ActionResult<IssueImageDto>> UploadImage(
        [FromRoute] Guid id,
        [FromForm] IFormFile file,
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
