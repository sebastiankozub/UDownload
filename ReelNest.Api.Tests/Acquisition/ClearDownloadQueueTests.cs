using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using ReelNest.Api.Acquisition;
using ReelNest.Api.Tests.Accounts;

namespace ReelNest.Api.Tests.Acquisition;

/// <summary><c>DELETE api/Downloads/queued</c>: only an admin clears the queue; the waiting jobs leave the list (R98).</summary>
public class ClearDownloadQueueTests
{
    private sealed record Cleared(int Dropped);

    private sealed record Listed(string Id, string State);

    private static QueuedStreamDownloadRequest Request(string id) =>
        new(id, "jNQXAC9IVRw", AudioFormatId: "140", VideoFormatId: "160");

    [Fact]
    public async Task An_admin_drops_the_waiting_jobs()
    {
        await using var app = new TestApp();
        var jobs = app.Services.GetRequiredService<DownloadJobs>();
        jobs.Queued(Request("b"));
        jobs.Queued(Request("c"));
        using var owner = app.CreateClient();

        var response = await owner.DeleteAsync("/api/Downloads/queued");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(new Cleared(2), await response.Content.ReadFromJsonAsync<Cleared>());
        Assert.Empty((await owner.GetFromJsonAsync<List<Listed>>("/api/Downloads"))!);
    }

    [Fact]
    public async Task A_member_gets_403_and_nothing_is_dropped()
    {
        await using var app = TestApp.Local();
        var jobs = app.Services.GetRequiredService<DownloadJobs>();
        jobs.Queued(Request("b"));
        using (var owner = await Family.Owner(app))
        {
            await Family.Create(owner, "Ann", "ann@example.com");
        }

        using var ann = await Family.SignedIn(app, "ann@example.com");

        var response = await ann.DeleteAsync("/api/Downloads/queued");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal([new Listed("b", "queued")], (await ann.GetFromJsonAsync<List<Listed>>("/api/Downloads"))!);
    }
}
