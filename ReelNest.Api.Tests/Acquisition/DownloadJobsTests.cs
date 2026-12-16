using ReelNest.Api.Acquisition;

namespace ReelNest.Api.Tests.Acquisition;

/// <summary>The download jobs Acquisition keeps in memory and the changes it sends (R95, R96).</summary>
public class DownloadJobsTests
{
    private static readonly string[] Output = Fixture.ReadLines("download-output.txt");

    private static QueuedStreamDownloadRequest Request(string id) =>
        new(id, "jNQXAC9IVRw", AudioFormatId: "140", VideoFormatId: "160");

    private static List<DownloadJobChange> Drain(DownloadJobSubscription subscription)
    {
        var changes = new List<DownloadJobChange>();
        while (subscription.Changes.TryRead(out var change))
        {
            changes.Add(change);
        }

        return changes;
    }

    [Fact]
    public void Follows_a_job_from_queued_to_finished()
    {
        var jobs = new DownloadJobs();

        jobs.Queued(Request("j1"));
        var queued = Assert.Single(jobs.List());
        Assert.Equal(new DownloadJob("j1", "jNQXAC9IVRw", "160", "140", DownloadJobState.Queued, 0, null, null, null, null, null), queued);

        jobs.Started("j1");
        Assert.Equal(DownloadJobState.Running, jobs.List().Single().State);

        foreach (var line in Output[..11])
        {
            jobs.Output("j1", line);
        }

        Assert.True(DownloadProgress.IsDestination(Output[10]));
        var firstFile = jobs.List().Single();
        Assert.Equal((1, 0d), (firstFile.File, firstFile.Percent));

        foreach (var line in Output[11..21])
        {
            jobs.Output("j1", line);
        }

        Assert.True(DownloadProgress.IsDestination(Output[20]));
        var secondFile = jobs.List().Single();
        Assert.Equal((2, 0d, null, null, null), (secondFile.File, secondFile.Percent, secondFile.Size, secondFile.Speed, secondFile.Eta));

        foreach (var line in Output[21..])
        {
            jobs.Output("j1", line);
        }

        Assert.Equal(100, jobs.List().Single().Percent);

        jobs.Finished("j1");
        var finished = jobs.List().Single();
        Assert.Equal(DownloadJobState.Finished, finished.State);
        Assert.Equal((2, 100d, "302.04KiB"), (finished.File, finished.Percent, finished.Size));
        Assert.Null(finished.Error);
    }

    [Fact]
    public void Keeps_the_error_of_a_failed_job()
    {
        var jobs = new DownloadJobs();
        jobs.Queued(Request("j1"));
        jobs.Started("j1");
        jobs.Output("j1", Output[10]);
        jobs.Output("j1", Output[15]);
        var running = jobs.List().Single();
        const string message =
            "yt-dlp download of https://www.youtube.com/watch?v=jNQXAC9IVRw timed out after 120 minutes; raise YtDlp:DownloadTimeoutSeconds or YtDlp:RateLimit.";

        jobs.Failed("j1", message);

        var failed = jobs.List().Single();
        Assert.Equal(running with { State = DownloadJobState.Failed, Error = message }, failed);
    }

    [Fact]
    public void Sends_a_change_only_when_the_whole_percent_moves()
    {
        var jobs = new DownloadJobs();
        jobs.Queued(Request("j1"));
        jobs.Started("j1");
        using var subscription = jobs.Subscribe();
        Assert.Equal(DownloadJobState.Running, subscription.Jobs.Single().State);

        foreach (var line in Output[10..20])
        {
            jobs.Output("j1", line);
        }

        jobs.Output("unknown", Output[15]);

        var changes = Drain(subscription).Select(change => change.Job!).ToList();
        Assert.Equal([0, 1.6, 3.7, 7.9, 16.3, 33.0, 66.6, 100.0], changes.Select(change => change.Percent!.Value));
        Assert.All(changes, change => Assert.Equal(("j1", 1), (change.Id, change.File)));
    }

    [Fact]
    public void Keeps_the_fifty_jobs_that_ended_last()
    {
        var jobs = new DownloadJobs();
        jobs.Queued(Request("running"));
        jobs.Started("running");
        var ended = Enumerable.Range(0, 51).Select(index => $"ended{index}").ToList();
        foreach (var id in ended)
        {
            jobs.Queued(Request(id));
        }

        jobs.Queued(Request("queued"));

        // They end in reverse queue order, so the job that ended first is the last one queued.
        for (var index = ended.Count - 1; index >= 0; index--)
        {
            jobs.Started(ended[index]);
            if (index % 2 == 0)
            {
                jobs.Finished(ended[index]);
            }
            else
            {
                jobs.Failed(ended[index], "failed");
            }
        }

        var listed = jobs.List().Select(job => job.Id).ToList();

        Assert.Equal(["running", .. ended[..50], "queued"], listed);
    }

    [Fact]
    public void Drops_only_the_waiting_jobs()
    {
        var jobs = new DownloadJobs();
        foreach (var id in new[] { "a", "b", "c", "d" })
        {
            jobs.Queued(Request(id));
        }

        jobs.Started("d");
        jobs.Finished("d");
        jobs.Started("a");
        using var first = jobs.Subscribe();
        using var second = jobs.Subscribe();

        var dropped = jobs.DropQueued();

        Assert.Equal(["b", "c"], dropped);
        Assert.Equal([("a", DownloadJobState.Running), ("d", DownloadJobState.Finished)], jobs.List().Select(job => (job.Id, job.State)));
        Assert.Equal([DownloadJobChange.Dropped("b"), DownloadJobChange.Dropped("c")], Drain(first));
        Assert.Equal([DownloadJobChange.Dropped("b"), DownloadJobChange.Dropped("c")], Drain(second));
    }

    [Fact]
    public void Dropping_with_nothing_waiting_changes_nothing()
    {
        var jobs = new DownloadJobs();
        jobs.Queued(Request("running"));
        jobs.Queued(Request("failed"));
        jobs.Started("failed");
        jobs.Failed("failed", "failed");
        jobs.Started("running");
        var before = jobs.List();
        using var subscription = jobs.Subscribe();

        var dropped = jobs.DropQueued();

        Assert.Empty(dropped);
        Assert.Equal(before, jobs.List());
        Assert.Empty(Drain(subscription));
    }

    [Fact]
    public void A_dropped_job_never_starts()
    {
        var jobs = new DownloadJobs();
        jobs.Queued(Request("b"));
        jobs.DropQueued();
        using var subscription = jobs.Subscribe();

        var started = jobs.Started("b");

        Assert.False(started);
        Assert.Empty(jobs.List());
        Assert.Empty(Drain(subscription));
    }
}
