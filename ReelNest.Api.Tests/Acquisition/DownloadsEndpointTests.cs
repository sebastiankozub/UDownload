using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using ReelNest.Api.Acquisition;
using ReelNest.Api.Discovery.Contracts;
using ReelNest.Api.Tests.Accounts;

namespace ReelNest.Api.Tests.Acquisition;

/// <summary><c>GET api/Downloads</c> and its stream: every job, for every signed-in user (R95, R96).</summary>
public class DownloadsEndpointTests
{
    private sealed record Listed(
        string Id, string VideoId, string? VideoFormatId, string? AudioFormatId, string State,
        int File, double? Percent, string? Size, string? Speed, string? Eta, string? Error);

    private sealed record Imported(string JobId);

    private sealed record SseMessage(string? Event, string Data);

    private static readonly JsonSerializerOptions WebJson = new(JsonSerializerDefaults.Web);

    private static readonly string[] Output = Fixture.ReadLines("download-output.txt");

    private static QueuedStreamDownloadRequest Request(string id) =>
        new(id, "jNQXAC9IVRw", AudioFormatId: "140", VideoFormatId: "160");

    private static async Task<HttpClient> Ann(TestApp app)
    {
        using var owner = await Family.Owner(app);
        await Family.Create(owner, "Ann", "ann@example.com");
        return await Family.SignedIn(app, "ann@example.com");
    }

    private static async Task<SseMessage?> NextMessage(StreamReader reader)
    {
        string? eventName = null;
        var data = new List<string>();
        while (await reader.ReadLineAsync() is { } line)
        {
            if (line.Length == 0)
            {
                if (data.Count > 0)
                {
                    return new SseMessage(eventName, string.Join('\n', data));
                }

                eventName = null;
                continue;
            }

            if (line.StartsWith("event: ", StringComparison.Ordinal))
            {
                eventName = line["event: ".Length..];
            }
            else if (line.StartsWith("data: ", StringComparison.Ordinal))
            {
                data.Add(line["data: ".Length..]);
            }
        }

        return null;
    }

    private static Listed Job(SseMessage? message)
    {
        Assert.NotNull(message);
        Assert.Null(message.Event);
        return JsonSerializer.Deserialize<Listed>(message.Data, WebJson)!;
    }

    [Fact]
    public async Task Every_signed_in_user_sees_every_job()
    {
        await using var app = TestApp.Local();
        var jobs = app.Services.GetRequiredService<DownloadJobs>();
        jobs.Queued(Request("j1"));
        jobs.Queued(Request("j2"));
        jobs.Started("j1");
        using var ann = await Ann(app);
        using var anonymous = app.CreateClient();

        var response = await ann.GetAsync("/api/Downloads");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;
        Assert.Equal(
            ["id", "videoId", "videoFormatId", "audioFormatId", "state", "file", "percent", "size", "speed", "eta", "error"],
            body[0].EnumerateObject().Select(property => property.Name));
        var listed = body.Deserialize<List<Listed>>(WebJson)!;
        Assert.Equal(
            [
                new Listed("j1", "jNQXAC9IVRw", "160", "140", "running", 0, null, null, null, null, null),
                new Listed("j2", "jNQXAC9IVRw", "160", "140", "queued", 0, null, null, null, null, null),
            ],
            listed);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync("/api/Downloads")).StatusCode);
    }

    [Fact]
    public async Task Stream_sends_the_jobs_then_each_change_then_done()
    {
        await using var app = TestApp.Local();
        var jobs = app.Services.GetRequiredService<DownloadJobs>();
        jobs.Queued(Request("done"));
        jobs.Started("done");
        jobs.Finished("done");
        jobs.Queued(Request("running"));
        jobs.Started("running");
        jobs.Output("running", Output[10]);
        using var owner = await Family.Owner(app);

        using var response = await owner.GetAsync("/api/Downloads/stream", HttpCompletionOption.ResponseHeadersRead);
        Assert.Equal("text/event-stream", response.Content.Headers.ContentType?.MediaType);
        using var reader = new StreamReader(await response.Content.ReadAsStreamAsync());

        var first = Job(await NextMessage(reader));
        Assert.Equal(("done", "finished"), (first.Id, first.State));
        var second = Job(await NextMessage(reader));
        Assert.Equal(("running", "running", 1, 0d), (second.Id, second.State, second.File, second.Percent!.Value));

        jobs.Output("running", Output[15]);
        var moved = Job(await NextMessage(reader));
        Assert.Equal(("running", "running", 16.3), (moved.Id, moved.State, moved.Percent!.Value));

        jobs.Finished("running");
        var finished = Job(await NextMessage(reader));
        Assert.Equal(("running", "finished"), (finished.Id, finished.State));

        var done = await NextMessage(reader);
        Assert.Equal(new SseMessage("done", "{}"), done);
        Assert.Null(await NextMessage(reader));
    }

    [Fact]
    public async Task Stream_ends_at_once_when_nothing_is_queued_or_running()
    {
        await using var app = TestApp.Local();
        var jobs = app.Services.GetRequiredService<DownloadJobs>();
        jobs.Queued(Request("finished"));
        jobs.Started("finished");
        jobs.Finished("finished");
        jobs.Queued(Request("failed"));
        jobs.Started("failed");
        jobs.Failed("failed", "yt-dlp download failed");
        using var owner = await Family.Owner(app);

        using var response = await owner.GetAsync("/api/Downloads/stream", HttpCompletionOption.ResponseHeadersRead);
        using var reader = new StreamReader(await response.Content.ReadAsStreamAsync());

        Assert.Equal("finished", Job(await NextMessage(reader)).Id);
        var failed = Job(await NextMessage(reader));
        Assert.Equal(("failed", "failed", "yt-dlp download failed"), (failed.Id, failed.State, failed.Error));
        Assert.Equal(new SseMessage("done", "{}"), await NextMessage(reader));
        Assert.Null(await NextMessage(reader));
    }

    [Fact]
    public async Task Stream_sends_each_dropped_job_then_done()
    {
        await using var app = TestApp.Local();
        var jobs = app.Services.GetRequiredService<DownloadJobs>();
        jobs.Queued(Request("b"));
        jobs.Queued(Request("c"));
        using var owner = await Family.Owner(app);

        using var response = await owner.GetAsync("/api/Downloads/stream", HttpCompletionOption.ResponseHeadersRead);
        using var reader = new StreamReader(await response.Content.ReadAsStreamAsync());
        var b = Job(await NextMessage(reader));
        var c = Job(await NextMessage(reader));
        Assert.Equal([("b", "queued"), ("c", "queued")], [(b.Id, b.State), (c.Id, c.State)]);

        jobs.DropQueued();

        Assert.Equal(new SseMessage("dropped", """{"id":"b"}"""), await NextMessage(reader));
        Assert.Equal(new SseMessage("dropped", """{"id":"c"}"""), await NextMessage(reader));
        Assert.Equal(new SseMessage("done", "{}"), await NextMessage(reader));
        Assert.Null(await NextMessage(reader));
    }

    [Fact]
    public async Task Stream_ends_at_once_when_there_are_no_jobs()
    {
        await using var app = TestApp.Local();
        using var owner = await Family.Owner(app);

        using var response = await owner.GetAsync("/api/Downloads/stream", HttpCompletionOption.ResponseHeadersRead);
        using var reader = new StreamReader(await response.Content.ReadAsStreamAsync());

        Assert.Equal(new SseMessage("done", "{}"), await NextMessage(reader));
        Assert.Null(await NextMessage(reader));
    }

    private sealed class FailingManifests : IVideoManifests
    {
        public const string Message = "No manifest in tests.";

        public Task<VideoManifest> ReadAsync(string url) => throw new InvalidOperationException(Message);
    }

    [Fact]
    public async Task An_imported_download_is_listed_and_fails_with_its_error()
    {
        await using var app = TestApp.Local(configure: builder =>
            builder.ConfigureTestServices(services => services.AddTransient<IVideoManifests, FailingManifests>()));
        using var owner = await Family.Owner(app);

        var response = await owner.PostAsJsonAsync("/api/StreamStorage/Import", new { videoId = "jNQXAC9IVRw", videoFormatIds = new[] { "160" } });
        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        var jobId = (await response.Content.ReadFromJsonAsync<Imported>())!.JobId;

        Listed? job = null;
        var deadline = DateTime.UtcNow.AddSeconds(10);
        while (DateTime.UtcNow < deadline)
        {
            job = (await owner.GetFromJsonAsync<List<Listed>>("/api/Downloads"))!.Single();
            if (job.State == "failed")
            {
                break;
            }

            await Task.Delay(50);
        }

        Assert.Equal(new Listed(jobId, "jNQXAC9IVRw", "160", null, "failed", 0, null, null, null, null, FailingManifests.Message), job);
    }
}
