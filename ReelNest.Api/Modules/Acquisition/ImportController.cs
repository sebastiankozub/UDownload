using Microsoft.AspNetCore.Mvc;
using ReelNest.Api.Discovery.Contracts;

namespace ReelNest.Api.Acquisition;

/// <summary>Queues a download of a format selection. Keeps the <c>api/StreamStorage/Import</c> route it had beside the stored files.</summary>
[Route("api/StreamStorage")]
[ApiController]
public class ImportController(IStreamDownloadQueue streamDownloadQueue) : ControllerBase
{
    private readonly IStreamDownloadQueue _streamDownloadQueue = streamDownloadQueue;

    // POST api/StreamStorage/Import
    [HttpPost("Import")]
    public async Task<IActionResult> PostImport([FromBody] StreamImportRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.VideoId))
        {
            return BadRequest("VideoId is required.");
        }

        if (request.AudioFormatIds.Count > 1)
        {
            return BadRequest("Only one audio stream can be selected.");
        }

        if (request.VideoFormatIds.Count > 1)
        {
            return BadRequest("Only one video stream can be selected.");
        }

        if (request.AudioFormatIds.Count == 0 && request.VideoFormatIds.Count == 0)
        {
            return BadRequest("Select at least one audio or video stream.");
        }

        string videoId;
        try
        {
            videoId = VideoLink.ParseId(request.VideoId);
        }
        catch (ArgumentException ex)
        {
            return Problem(detail: ex.Message, statusCode: StatusCodes.Status400BadRequest);
        }

        var jobId = Guid.NewGuid().ToString("N");

        await _streamDownloadQueue.QueueAsync(
            new QueuedStreamDownloadRequest(
                jobId,
                videoId,
                request.AudioFormatIds.FirstOrDefault(),
                request.VideoFormatIds.FirstOrDefault()),
            cancellationToken);

        return Accepted(new
        {
            jobId,
            status = "queued",
            videoId,
            audioFormatId = request.AudioFormatIds.FirstOrDefault(),
            videoFormatId = request.VideoFormatIds.FirstOrDefault(),
        });
    }
}

public sealed class StreamImportRequest
{
    public string VideoId { get; set; } = string.Empty;
    public List<string> AudioFormatIds { get; set; } = [];
    public List<string> VideoFormatIds { get; set; } = [];
}
