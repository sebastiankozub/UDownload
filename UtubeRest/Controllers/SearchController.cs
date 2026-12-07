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

        var (results, failure) = await _ytService.SearchAsync(q, count, filter, source);
        if (failure is not null)
        {
            return Problem(title: failure.Kind, detail: failure.Message, statusCode: StatusCodes.Status502BadGateway);
        }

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
        // EventSource cannot read the body of an error answer, so every failure,
        // a rejected search too, is a `failed` event in an event stream.
        await BeginEventStreamAsync(cancellationToken);

        SearchFilter filter;
        SourceFilter source;
        try
        {
            if (string.IsNullOrWhiteSpace(q))
                throw new ArgumentException("Missing q");

            filter = SearchFilter.Create(minDuration, maxDuration, minViews, title);
            source = SourceFilter.Create(uploaded, length, features, order);
            source.CheckAgainst(filter);
        }
        catch (ArgumentException ex)
        {
            await WriteFailedAsync(new SearchFailure(SearchFailure.Rejected, ex.Message), cancellationToken);
            return;
        }

        try
        {
            var failure = await _ytService.SearchStreamAsync(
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

            if (failure is not null)
            {
                await WriteFailedAsync(failure, cancellationToken);
                return;
            }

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

    private async Task BeginEventStreamAsync(CancellationToken cancellationToken)
    {
        Response.ContentType = "text/event-stream";
        Response.Headers.Append("Cache-Control", "no-cache");
        Response.Headers.Append("X-Accel-Buffering", "no");

        await Response.WriteAsync(": search stream\n\n", cancellationToken);
        await Response.Body.FlushAsync(cancellationToken);
    }

    private Task WriteFailedAsync(SearchFailure failure, CancellationToken cancellationToken) =>
        WriteSseMessageAsync(JsonSerializer.Serialize(failure, SseJsonOptions), cancellationToken, "failed");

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
