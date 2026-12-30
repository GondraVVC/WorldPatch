namespace WorldPatch.Application.Issues;

/// <summary>
/// Input for uploading an image to an issue. <see cref="Content"/> is the raw
/// uploaded bytes as sent by the client; the declared <see cref="ContentType"/>
/// is never trusted on its own, it is verified by actually decoding the bytes
/// as an image (see IIssueImageService).
/// </summary>
public sealed record UploadIssueImageRequest(
    byte[] Content,
    string ContentType,
    string FileName);
