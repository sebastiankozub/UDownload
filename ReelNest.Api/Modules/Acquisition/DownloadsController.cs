using System.Text.Json;
using Microsoft.AspNetCore.Mvc;

namespace ReelNest.Api.Acquisition;

/// <summary>The download jobs and their progress, the same for every signed-in user (R95, R96).</summary>
[Route("api/Downloads")]
[ApiController]
public class DownloadsController(DownloadJobs downloadJobs) : ControllerBase
{
    private static readonly JsonSerializerOptions SseJsonOptions = new(JsonSerializerDefaults.Web);
    private readonly DownloadJobs _downloadJobs = downloadJobs;

    // GET api/Downloads
    [HttpGet]
    public ActionResult<IReadOnlyList<DownloadJob>> Get() => Ok(_downloadJobs.List());

    // GET api/Downloads/stream
    /// <summary>
    /// Server-sent events: each job as a message, then each change of a job as one, then <c>event: done</c>
    /// once nothing is queued or running.
    /// </summary>
    [HttpGet("stream")]
    public async Task Stream(CancellationToken cancellationToken)
    {
        using var subscription = _downloadJobs.Subscribe();
        await BeginEventStreamAsync(cancellationToken);

        var going = new HashSet<string>();
        foreach (var job in subscription.Jobs)
        {
            Follow(going, job);
            await WriteJobAsync(job, cancellationToken);
        }

        while (going.Count > 0)
        {
            var change = await subscription.Changes.ReadAsync(cancellationToken);
            Follow(going, change);
            await WriteJobAsync(change, cancellationToken);
        }

        await WriteSseMessageAsync("{}", cancellationToken, "done");
    }

    /// <summary>Keeps the ids of the jobs that are queued or running.</summary>
    private static void Follow(HashSet<string> going, DownloadJob job)
    {
        if (job.HasEnded)
        {
            going.Remove(job.Id);
        }
        else
        {
            going.Add(job.Id);
        }
    }

    private Task WriteJobAsync(DownloadJob job, CancellationToken cancellationToken) =>
        WriteSseMessageAsync(JsonSerializer.Serialize(job, SseJsonOptions), cancellationToken);

    private async Task BeginEventStreamAsync(CancellationToken cancellationToken)
    {
        Response.ContentType = "text/event-stream";
        Response.Headers.Append("Cache-Control", "no-cache");
        Response.Headers.Append("X-Accel-Buffering", "no");

        await Response.WriteAsync(": downloads stream\n\n", cancellationToken);
        await Response.Body.FlushAsync(cancellationToken);
    }

    private async Task WriteSseMessageAsync(string data, CancellationToken cancellationToken, string? eventName = null)
    {
        if (!string.IsNullOrEmpty(eventName))
        {
            await Response.WriteAsync($"event: {eventName}\n", cancellationToken);
        }

        await Response.WriteAsync($"data: {data}\n\n", cancellationToken);
        await Response.Body.FlushAsync(cancellationToken);
    }
}
