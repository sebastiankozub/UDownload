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
    // GET api/search?q=lofi&count=20&type=playlist&title=rain
    // GET api/search?q=lofi&count=20&type=channel&title=girl
    // Swagger keeps one type per status code: with type=playlist the answer is PlaylistResult[], with type=channel ChannelResult[].
    [HttpGet]
    [ProducesResponseType<IEnumerable<SearchResult>>(StatusCodes.Status200OK)]
    public async Task<ActionResult> Get(
        [FromQuery] string? q,
        [FromQuery] int count = 4,
        [FromQuery] int? minDuration = null,
        [FromQuery] int? maxDuration = null,
        [FromQuery] long? minViews = null,
        [FromQuery] string? title = null,
        [FromQuery] string? uploaded = null,
        [FromQuery] string? length = null,
        [FromQuery] string? features = null,
        [FromQuery] string? order = null,
        [FromQuery] string? type = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(q))
            return BadRequest("Missing q");

        SearchKind kind;
        SearchFilter filter;
        SourceFilter source;
        try
        {
            (kind, filter, source) = CreateSearch(minDuration, maxDuration, minViews, title, uploaded, length, features, order, type);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }

        SearchFailure? failure;
        object results;
        if (kind.IsPlaylist)
        {
            var playlists = new List<PlaylistResult>();
            failure = await _ytService.SearchPlaylistsStreamAsync(q, count, filter, playlist =>
            {
                playlists.Add(playlist);
                return Task.CompletedTask;
            }, cancellationToken);
            results = playlists;
        }
        else if (kind.IsChannel)
        {
            var channels = new List<ChannelResult>();
            failure = await _ytService.SearchChannelsStreamAsync(q, count, filter, channel =>
            {
                channels.Add(channel);
                return Task.CompletedTask;
            }, cancellationToken);
            results = channels;
        }
        else
        {
            (var videos, failure) = await _ytService.SearchAsync(q, count, filter, source, cancellationToken);
            results = videos;
        }

        if (failure is not null)
        {
            return Problem(title: failure.Kind, detail: failure.Message, statusCode: StatusCodes.Status502BadGateway);
        }

        return Ok(results);
    }

    [HttpGet("stream")]
    public async Task Stream(
        // Nullable: a required q would get MVC's 400, which EventSource cannot read; it is rejected below.
        [FromQuery] string? q,
        [FromQuery] int count = 4,
        [FromQuery] int? minDuration = null,
        [FromQuery] int? maxDuration = null,
        [FromQuery] long? minViews = null,
        [FromQuery] string? title = null,
        [FromQuery] string? uploaded = null,
        [FromQuery] string? length = null,
        [FromQuery] string? features = null,
        [FromQuery] string? order = null,
        [FromQuery] string? type = null,
        CancellationToken cancellationToken = default)
    {
        // EventSource cannot read the body of an error answer, so every failure,
        // a rejected search too, is a `failed` event in an event stream.
        await BeginEventStreamAsync(cancellationToken);

        SearchKind kind;
        SearchFilter filter;
        SourceFilter source;
        try
        {
            if (string.IsNullOrWhiteSpace(q))
                throw new ArgumentException("Missing q");

            (kind, filter, source) = CreateSearch(minDuration, maxDuration, minViews, title, uploaded, length, features, order, type);
        }
        catch (ArgumentException ex)
        {
            await WriteFailedAsync(new SearchFailure(SearchFailure.Rejected, ex.Message), cancellationToken);
            return;
        }

        await RunStreamAsync(async () =>
        {
            var failure = kind.IsPlaylist
                ? await _ytService.SearchPlaylistsStreamAsync(q!, count, filter, result => WriteResultAsync(result, cancellationToken), cancellationToken)
                : kind.IsChannel
                    ? await _ytService.SearchChannelsStreamAsync(q!, count, filter, result => WriteResultAsync(result, cancellationToken), cancellationToken)
                    : await _ytService.SearchStreamAsync(q!, count, filter, source, result => WriteResultAsync(result, cancellationToken), cancellationToken);

            return (failure, "complete");
        }, cancellationToken);
    }

    // GET api/search/playlist/stream?id=PLOzDu-MXXLlgKMA3S2FXY_XVyDrukc0si&count=20
    /// <summary>The videos of one playlist as Server-Sent Events; <c>done</c> carries the playlist's video count.</summary>
    [HttpGet("playlist/stream")]
    public async Task PlaylistStream(
        [FromQuery] string? id,
        [FromQuery] int count = 20,
        CancellationToken cancellationToken = default)
    {
        await BeginEventStreamAsync(cancellationToken);

        try
        {
            PlaylistCommand.CheckId(id);
        }
        catch (ArgumentException ex)
        {
            await WriteFailedAsync(new SearchFailure(SearchFailure.Rejected, ex.Message), cancellationToken);
            return;
        }

        await RunStreamAsync(async () =>
        {
            var (failure, playlistCount) = await _ytService.PlaylistVideosStreamAsync(
                id!, count, video => WriteResultAsync(video, cancellationToken), cancellationToken);

            return (failure, JsonSerializer.Serialize(new { playlistCount }, SseJsonOptions));
        }, cancellationToken);
    }

    // GET api/search/channel/stream?id=UCSJ4gkVC6NrvII8umztf0Ow&count=20&q=christmas
    /// <summary>
    /// The videos of one channel's videos tab, or of its channel search when <paramref name="q"/> is given,
    /// as Server-Sent Events; <c>done</c> carries <c>complete</c>.
    /// </summary>
    [HttpGet("channel/stream")]
    public async Task ChannelStream(
        [FromQuery] string? id,
        [FromQuery] int count = 20,
        [FromQuery] string? q = null,
        CancellationToken cancellationToken = default)
    {
        await BeginEventStreamAsync(cancellationToken);

        try
        {
            ChannelCommand.CheckId(id);
        }
        catch (ArgumentException ex)
        {
            await WriteFailedAsync(new SearchFailure(SearchFailure.Rejected, ex.Message), cancellationToken);
            return;
        }

        await RunStreamAsync(async () =>
        {
            var failure = await _ytService.ChannelVideosStreamAsync(
                id!, count, q, video => WriteResultAsync(video, cancellationToken), cancellationToken);

            return (failure, "complete");
        }, cancellationToken);
    }

    // GET api/search/url/stream?url=https%3A%2F%2Fwww.youtube.com%2Fplaylist%3Flist%3DPL...&count=20
    /// <summary>
    /// The videos a pasted search, playlist or channel link points to, as Server-Sent Events (R19; a video link lists none):
    /// first a <c>link</c> event with what the link is, then the videos; <c>done</c> carries the playlist's video count, if any.
    /// </summary>
    [HttpGet("url/stream")]
    public async Task UrlStream(
        [FromQuery] string? url,
        [FromQuery] int count = 20,
        CancellationToken cancellationToken = default)
    {
        await BeginEventStreamAsync(cancellationToken);

        PastedUrl link;
        try
        {
            link = PastedUrl.Parse(url);
        }
        catch (ArgumentException ex)
        {
            await WriteFailedAsync(new SearchFailure(SearchFailure.Rejected, ex.Message), cancellationToken);
            return;
        }

        await WriteSseMessageAsync(JsonSerializer.Serialize(link, SseJsonOptions), cancellationToken, "link");

        // A video is opened by the page, not listed: nothing to run.
        if (link.Kind == PastedUrl.Video)
        {
            await WriteSseMessageAsync(JsonSerializer.Serialize(new { playlistCount = (int?)null }, SseJsonOptions), cancellationToken, "done");
            return;
        }

        await RunStreamAsync(async () =>
        {
            var (failure, playlistCount) = await _ytService.PastedUrlStreamAsync(
                link, count, video => WriteResultAsync(video, cancellationToken), cancellationToken);

            return (failure, JsonSerializer.Serialize(new { playlistCount }, SseJsonOptions));
        }, cancellationToken);
    }

    private static (SearchKind, SearchFilter, SourceFilter) CreateSearch(
        int? minDuration, int? maxDuration, long? minViews, string? title,
        string? uploaded, string? length, string? features, string? order, string? type)
    {
        var kind = SearchKind.Create(type);
        var filter = SearchFilter.Create(minDuration, maxDuration, minViews, title);
        var source = SourceFilter.Create(uploaded, length, features, order);
        source.CheckAgainst(filter);
        kind.CheckAgainst(filter, source);
        return (kind, filter, source);
    }

    /// <summary>Ends the stream with <c>failed</c>, or with <c>done</c> and the given data.</summary>
    private async Task RunStreamAsync(Func<Task<(SearchFailure? Failure, string DoneData)>> run, CancellationToken cancellationToken)
    {
        try
        {
            var (failure, doneData) = await run();
            if (failure is not null)
            {
                await WriteFailedAsync(failure, cancellationToken);
                return;
            }

            await WriteSseMessageAsync(doneData, cancellationToken, "done");
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
    }

    private Task WriteResultAsync<T>(T result, CancellationToken cancellationToken) =>
        WriteSseMessageAsync(JsonSerializer.Serialize(result, SseJsonOptions), cancellationToken);

    [HttpGet("fetchmanifest/{videoId}")]
    public async Task<ActionResult<AvManifest>> FetchManifest(string videoId)
    {
        if (string.IsNullOrWhiteSpace(videoId))
        {
            return BadRequest("Missing videoId");
        }

        try
        {
            // Routing leaves an encoded slash in a path segment, so a link arrives with %2F in it.
            var manifest = await _ytService.FetchManifestAsync(videoId.Replace("%2F", "/", StringComparison.OrdinalIgnoreCase));
            return Ok(manifest);
        }
        catch (ArgumentException ex)
        {
            return Problem(detail: ex.Message, statusCode: StatusCodes.Status400BadRequest);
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
