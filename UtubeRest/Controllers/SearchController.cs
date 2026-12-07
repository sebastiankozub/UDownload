using Microsoft.AspNetCore.Mvc;
using System.Text.Json;
using UtubeRest.Service;
using UtubeRest.ViewModel;

namespace UtubeRest.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SearchController : ControllerBase
{
    private static readonly JsonSerializerOptions SseJsonOptions = new(JsonSerializerDefaults.Web);
    private readonly YtService _ytService;

    public SearchController(YtService ytService)
    {
        _ytService = ytService;
    }

    // GET api/search?q=some query&count=4&minDuration=60&maxDuration=600&minViews=1000&title=/live|remix/&uploaded=week&length=long&features=hd,4k&order=views
    [HttpGet]
    public async Task<ActionResult<IEnumerable<SearchResult>>> Get(
        [FromQuery] string q,
        [FromQuery] int count = 4,
        [FromQuery] int? minDuration = null,
        [FromQuery] int? maxDuration = null,
        [FromQuery] long? minViews = null,
        [FromQuery] string? title = null,
        [FromQuery] string? uploaded = null,
        [FromQuery] string? length = null,
        [FromQuery] string? features = null,
        [FromQuery] string? order = null)
    {
        if (string.IsNullOrWhiteSpace(q))
            return BadRequest("Missing q");

        SearchFilter filter;
        SourceFilter source;
        try
        {
            filter = SearchFilter.Create(minDuration, maxDuration, minViews, title);
            source = SourceFilter.Create(uploaded, length, features, order);
            source.CheckAgainst(filter);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }

        var results = await _ytService.SearchAsync(q, count, filter, source);
        return Ok(results);
    }

    [HttpGet("stream")]
    public async Task Stream(
        [FromQuery] string q,
        [FromQuery] int count = 4,
        [FromQuery] int? minDuration = null,
        [FromQuery] int? maxDuration = null,
        [FromQuery] long? minViews = null,
        [FromQuery] string? title = null,
        [FromQuery] string? uploaded = null,
        [FromQuery] string? length = null,
        [FromQuery] string? features = null,
        [FromQuery] string? order = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(q))
        {
            Response.StatusCode = StatusCodes.Status400BadRequest;
            await Response.WriteAsync("Missing q", cancellationToken);
            return;
        }

        SearchFilter filter;
        SourceFilter source;
        try
        {
            filter = SearchFilter.Create(minDuration, maxDuration, minViews, title);
            source = SourceFilter.Create(uploaded, length, features, order);
            source.CheckAgainst(filter);
        }
        catch (ArgumentException ex)
        {
            Response.StatusCode = StatusCodes.Status400BadRequest;
            await Response.WriteAsync(ex.Message, cancellationToken);
            return;
        }

        Response.ContentType = "text/event-stream";
        Response.Headers.Append("Cache-Control", "no-cache");
        Response.Headers.Append("X-Accel-Buffering", "no");

        await Response.WriteAsync(": search stream\n\n", cancellationToken);
        await Response.Body.FlushAsync(cancellationToken);

        try
        {
            await _ytService.SearchStreamAsync(
                q,
                count,
                filter,
                source,
                async result =>
                {
                    var payload = JsonSerializer.Serialize(result, SseJsonOptions);
                    await WriteSseMessageAsync(payload, cancellationToken);
                },
                cancellationToken);

            await WriteSseMessageAsync("complete", cancellationToken, "done");
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
    }

    [HttpGet("fetchmanifest/{videoId}")]
    public async Task<ActionResult<AvManifest>> FetchManifest(string videoId)
    {
        if (string.IsNullOrWhiteSpace(videoId))
        {
            return BadRequest("Missing videoId");
        }

        try
        {
            var manifest = await _ytService.FetchManifestAsync(videoId);
            return Ok(manifest);
        }
        catch (InvalidOperationException ex)
        {
            return Problem(detail: ex.Message, statusCode: StatusCodes.Status502BadGateway);
        }
    }

    private async Task WriteSseMessageAsync(string data, CancellationToken cancellationToken, string? eventName = null)
    {
        if (!string.IsNullOrEmpty(eventName))
        {
            await Response.WriteAsync($"event: {eventName}\n", cancellationToken);
        }

        foreach (var line in data.Split('\n'))
        {
            await Response.WriteAsync($"data: {line}\n", cancellationToken);
        }

        await Response.WriteAsync("\n", cancellationToken);
        await Response.Body.FlushAsync(cancellationToken);
    }
}
