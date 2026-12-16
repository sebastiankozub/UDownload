using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Channels;

namespace ReelNest.Api.Acquisition
{
    /// <summary>Where a download job is (R95); written in lower case.</summary>
    [JsonConverter(typeof(DownloadJobStateConverter))]
    public enum DownloadJobState
    {
        Queued,
        Running,
        Finished,
        Failed,
    }

    internal sealed class DownloadJobStateConverter() : JsonStringEnumConverter<DownloadJobState>(JsonNamingPolicy.CamelCase);

    /// <summary>
    /// A queued selection, its state and its download progress: which file of the selection (1, or 2 for the audio of
    /// a merge; 0 before the first) and what that file's last progress line said (R95, R96).
    /// </summary>
    public sealed record DownloadJob(
        string Id,
        string VideoId,
        string? VideoFormatId,
        string? AudioFormatId,
        DownloadJobState State,
        int File,
        double? Percent,
        string? Size,
        string? Speed,
        string? Eta,
        string? Error)
    {
        [JsonIgnore]
        public bool HasEnded => State is DownloadJobState.Finished or DownloadJobState.Failed;
    }

    /// <summary>What a subscriber hears: a job that changed, or the id of a waiting job dropped by clearing the queue (R98).</summary>
    public sealed record DownloadJobChange(DownloadJob? Job, string? DroppedId)
    {
        public static DownloadJobChange Changed(DownloadJob job) => new(job, null);

        public static DownloadJobChange Dropped(string id) => new(null, id);
    }

    /// <summary>The jobs at the moment of subscribing and every later change, with none falling between them.</summary>
    public sealed class DownloadJobSubscription(IReadOnlyList<DownloadJob> jobs, ChannelReader<DownloadJobChange> changes, Action unsubscribe)
        : IDisposable
    {
        public IReadOnlyList<DownloadJob> Jobs { get; } = jobs;

        public ChannelReader<DownloadJobChange> Changes { get; } = changes;

        public void Dispose() => unsubscribe();
    }

    /// <summary>
    /// The download jobs, in queue order, the same for every user; kept in memory only, with the
    /// <see cref="EndedKept"/> that ended last (R95). Each change goes to every subscriber (R96).
    /// </summary>
    public sealed class DownloadJobs
    {
        public const int EndedKept = 50;

        private readonly object _gate = new();
        private readonly List<DownloadJob> _jobs = [];
        private readonly Queue<string> _ended = new();
        private readonly List<Channel<DownloadJobChange>> _subscribers = [];

        public void Queued(QueuedStreamDownloadRequest request)
        {
            var job = new DownloadJob(
                request.JobId, request.VideoId, request.VideoFormatId, request.AudioFormatId,
                DownloadJobState.Queued, 0, null, null, null, null, null);
            lock (_gate)
            {
                _jobs.Add(job);
                Send(job);
            }
        }

        /// <summary>A waiting job starts running; false when it is no longer listed or no longer waiting (dropped, R98).</summary>
        public bool Started(string id) =>
            Change(id, job => job.State == DownloadJobState.Queued ? job with { State = DownloadJobState.Running } : job);

        /// <summary>
        /// Clears the queue (R98): the waiting jobs leave the list and never start; running and ended jobs stay.
        /// Each subscriber hears a drop per job. Returns the dropped ids, in queue order.
        /// </summary>
        public IReadOnlyList<string> DropQueued()
        {
            lock (_gate)
            {
                var dropped = _jobs.Where(job => job.State == DownloadJobState.Queued).Select(job => job.Id).ToList();
                _jobs.RemoveAll(job => job.State == DownloadJobState.Queued);
                foreach (var id in dropped)
                {
                    Send(DownloadJobChange.Dropped(id));
                }

                return dropped;
            }
        }

        /// <summary>A stdout line of the job's <c>yt-dlp</c>: a next file or a moved whole percent changes the job (R96).</summary>
        public void Output(string id, string line)
        {
            if (DownloadProgress.IsDestination(line))
            {
                Change(id, job => job with { File = job.File + 1, Percent = 0, Size = null, Speed = null, Eta = null });
                return;
            }

            if (DownloadProgress.Parse(line) is not { } progress)
            {
                return;
            }

            Change(id, job => job.Percent is { } percent && Math.Floor(percent) == Math.Floor(progress.Percent)
                ? job
                : job with { Percent = progress.Percent, Size = progress.Size, Speed = progress.Speed, Eta = progress.Eta });
        }

        public void Finished(string id) => End(id, job => job with { State = DownloadJobState.Finished });

        public void Failed(string id, string message) => End(id, job => job with { State = DownloadJobState.Failed, Error = message });

        public IReadOnlyList<DownloadJob> List()
        {
            lock (_gate)
            {
                return [.. _jobs];
            }
        }

        public DownloadJobSubscription Subscribe()
        {
            var channel = Channel.CreateUnbounded<DownloadJobChange>(new UnboundedChannelOptions { SingleReader = true });
            lock (_gate)
            {
                _subscribers.Add(channel);
                return new DownloadJobSubscription([.. _jobs], channel.Reader, () => Unsubscribe(channel));
            }
        }

        private void Unsubscribe(Channel<DownloadJobChange> channel)
        {
            lock (_gate)
            {
                _subscribers.Remove(channel);
            }

            channel.Writer.TryComplete();
        }

        private void End(string id, Func<DownloadJob, DownloadJob> end)
        {
            lock (_gate)
            {
                if (!Change(id, job => job.HasEnded ? job : end(job)))
                {
                    return;
                }

                _ended.Enqueue(id);
                while (_ended.Count > EndedKept)
                {
                    var dropped = _ended.Dequeue();
                    _jobs.RemoveAll(job => job.Id == dropped);
                }
            }
        }

        /// <summary>Applies a change to the job with that id and sends it when it changed anything; an unknown id changes nothing.</summary>
        private bool Change(string id, Func<DownloadJob, DownloadJob> change)
        {
            lock (_gate)
            {
                var index = _jobs.FindIndex(job => job.Id == id);
                if (index < 0)
                {
                    return false;
                }

                var changed = change(_jobs[index]);
                if (changed == _jobs[index])
                {
                    return false;
                }

                _jobs[index] = changed;
                Send(changed);
                return true;
            }
        }

        private void Send(DownloadJob job) => Send(DownloadJobChange.Changed(job));

        private void Send(DownloadJobChange change)
        {
            foreach (var subscriber in _subscribers)
            {
                subscriber.Writer.TryWrite(change);
            }
        }
    }
}
