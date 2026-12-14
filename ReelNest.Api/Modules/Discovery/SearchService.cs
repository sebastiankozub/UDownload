using System.Text.Json;
using Microsoft.Extensions.Options;
using ReelNest.Api.Discovery.Contracts;
using ReelNest.Api.YtDlp;

namespace ReelNest.Api.Discovery
{
    /// <summary>Searches YouTube and reads manifests through <c>yt-dlp</c> (Discovery's part of the old <c>YtService</c>).</summary>
    public class SearchService : IVideoManifests
    {
        private static readonly JsonSerializerOptions SearchJsonOptions = new()
        {
            PropertyNameCaseInsensitive = true,
        };

        private readonly YtDlpOptions _ytDlpOptions;
        private readonly ILogger<SearchService> _logger;

        public SearchService(IOptions<YtDlpOptions> ytDlpOptions, ILogger<SearchService> logger)
        {
            _ytDlpOptions = ytDlpOptions.Value;
            _logger = logger;
        }


        /// <summary>The manifest of one video, parsed and as <c>yt-dlp</c> wrote it.</summary>
        public async Task<VideoManifest> ReadAsync(string url)
        {
            var ytDlpVideoManifestCommand = ManifestCommand.Build(url, YtDlpArgs.Manifest(_ytDlpOptions));
            var (ytDlpManifest, errorOutput) = await CaptureAsync(ytDlpVideoManifestCommand);

            if (string.IsNullOrWhiteSpace(ytDlpManifest))
            {
                throw new InvalidOperationException($"yt-dlp returned no manifest output. {errorOutput}".Trim());
            }

            var ytManifestObject = JsonSerializer.Deserialize<AvYtManifest>(ytDlpManifest, SearchJsonOptions);
            if (ytManifestObject is null)
            {
                throw new InvalidOperationException("yt-dlp manifest output could not be deserialized.");
            }

            return new VideoManifest(ytManifestObject, ytDlpManifest);
        }

        /// <summary>All results of a search, or the search failure that ended it (results so far are dropped).</summary>
        public async Task<(IEnumerable<SearchResult> Results, SearchFailure? Failure)> SearchAsync(
            string query, int count, SearchFilter filter, SourceFilter source, CancellationToken cancellationToken = default)
        {
            var results = new List<SearchResult>();

            var failure = await SearchStreamAsync(
                query,
                count,
                filter,
                source,
                result =>
                {
                    results.Add(result);
                    return Task.CompletedTask;
                },
                cancellationToken);

            return (results, failure);
        }

        /// <summary>
        /// Passes each search result on as it arrives. Returns the search failure, or null when
        /// <c>yt-dlp</c> ended normally. A cancel by the caller is thrown, never a failure.
        /// </summary>
        public async Task<SearchFailure?> SearchStreamAsync(
            string query,
            int count,
            SearchFilter filter,
            SourceFilter source,
            Func<SearchResult, Task> onResult,
            CancellationToken cancellationToken = default)
        {
            var cmd = SearchCommand.Build(query, count, YtDlpArgs.Listing(_ytDlpOptions), source);
            var results = new SearchResults(filter, source);

            return await StreamListingAsync(cmd, $"Search {query}", async line =>
            {
                if (results.Accept(line) is { } result)
                {
                    await onResult(result);
                }
            }, cancellationToken);
        }

        /// <summary>Passes each playlist of a playlist search on as it arrives (R16); failures as in <see cref="SearchStreamAsync"/>.</summary>
        public async Task<SearchFailure?> SearchPlaylistsStreamAsync(
            string query,
            int count,
            SearchFilter filter,
            Func<PlaylistResult, Task> onResult,
            CancellationToken cancellationToken = default)
        {
            var cmd = SearchCommand.BuildPlaylistSearch(query, count, YtDlpArgs.Listing(_ytDlpOptions));
            var results = new PlaylistResults(filter);

            return await StreamListingAsync(cmd, $"Playlist search {query}", async line =>
            {
                if (results.Accept(line) is { } result)
                {
                    await onResult(result);
                }
            }, cancellationToken);
        }

        /// <summary>
        /// Passes each video of one playlist on as it arrives. Returns the failure and the playlist's
        /// video count when yt-dlp told it. The id must pass <see cref="PlaylistCommand.CheckId"/> (R15).
        /// </summary>
        public async Task<(SearchFailure? Failure, int? PlaylistCount)> PlaylistVideosStreamAsync(
            string playlistId,
            int count,
            Func<SearchResult, Task> onVideo,
            CancellationToken cancellationToken = default)
        {
            var cmd = PlaylistCommand.Build(playlistId, count, YtDlpArgs.Listing(_ytDlpOptions));
            var videos = new SearchResults();

            var failure = await StreamListingAsync(cmd, $"Playlist {playlistId}", async line =>
            {
                if (videos.Accept(line) is { } video)
                {
                    await onVideo(video);
                }
            }, cancellationToken);

            return (failure, videos.PlaylistCount);
        }

        /// <summary>Passes each channel of a channel search on as it arrives (R16); failures as in <see cref="SearchStreamAsync"/>.</summary>
        public async Task<SearchFailure?> SearchChannelsStreamAsync(
            string query,
            int count,
            SearchFilter filter,
            Func<ChannelResult, Task> onResult,
            CancellationToken cancellationToken = default)
        {
            var cmd = SearchCommand.BuildChannelSearch(query, count, YtDlpArgs.Listing(_ytDlpOptions));
            var results = new ChannelResults(filter);

            return await StreamListingAsync(cmd, $"Channel search {query}", async line =>
            {
                if (results.Accept(line) is { } result)
                {
                    await onResult(result);
                }
            }, cancellationToken);
        }

        /// <summary>
        /// Passes each video of one channel's videos tab, or of its channel search when a phrase is given, on as it arrives (YouTube gives no total).
        /// The id must pass <see cref="ChannelCommand.CheckId"/> (R17).
        /// </summary>
        public async Task<SearchFailure?> ChannelVideosStreamAsync(
            string channelId,
            int count,
            string? phrase,
            Func<SearchResult, Task> onVideo,
            CancellationToken cancellationToken = default)
        {
            var cmd = ChannelCommand.Build(channelId, count, YtDlpArgs.Listing(_ytDlpOptions), phrase);
            var what = string.IsNullOrWhiteSpace(phrase) ? $"Channel {channelId}" : $"Channel {channelId} search {phrase}";

            var videos = ChannelCommand.Results(count, phrase);
            return await StreamVideosUntilFullAsync(cmd, what, videos, onVideo, cancellationToken);
        }

        /// <summary>
        /// Passes each video a pasted link points to on as it arrives (R19). Returns the failure and,
        /// for a playlist, its video count when yt-dlp told it.
        /// </summary>
        public async Task<(SearchFailure? Failure, int? PlaylistCount)> PastedUrlStreamAsync(
            PastedUrl link,
            int count,
            Func<SearchResult, Task> onVideo,
            CancellationToken cancellationToken = default)
        {
            var cmd = link.Build(count, YtDlpArgs.Listing(_ytDlpOptions));
            var videos = link.Results(count);

            var failure = await StreamVideosUntilFullAsync(
                cmd, $"Pasted {link.Kind} {link.Id} {link.Query ?? link.Phrase}", videos, onVideo, cancellationToken);

            // On a search line the count is only what was asked for.
            return (failure, link.Kind == PastedUrl.Playlist ? videos.PlaylistCount : null);
        }

        /// <summary>Runs a listing and stops it once the video results are full, as a normal end.</summary>
        private async Task<SearchFailure?> StreamVideosUntilFullAsync(
            string cmd, string what, SearchResults videos, Func<SearchResult, Task> onVideo, CancellationToken cancellationToken)
        {
            using var full = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            try
            {
                return await StreamListingAsync(cmd, what, async line =>
                {
                    if (videos.Accept(line) is { } video)
                    {
                        await onVideo(video);
                    }

                    if (videos.IsFull)
                    {
                        full.Cancel();
                    }
                }, full.Token);
            }
            catch (OperationCanceledException) when (videos.IsFull && !cancellationToken.IsCancellationRequested)
            {
                // Stopped because count videos are listed: a normal end, not a failure (R12, R13).
                return null;
            }
        }

        /// <summary>Runs a flat listing, line by line; returns the failure that ended it, or null.</summary>
        private async Task<SearchFailure?> StreamListingAsync(
            string cmd, string what, Func<string, Task> onLine, CancellationToken cancellationToken)
        {
            var outcome = await OsService.RunUnixCommandStreamingAsync(
                cmd,
                onLine,
                cancellationToken: cancellationToken,
                timeout: _ytDlpOptions.SearchTimeLimit());

            var failure = SearchFailure.From(outcome.ExitCode, outcome.Error, outcome.TimedOut);
            if (failure is not null)
            {
                _logger.LogWarning(
                    "{What} failed ({Kind}), exit code {ExitCode}, timed out {TimedOut}. Last yt-dlp stderr lines:\n{Stderr}",
                    what, failure.Kind, outcome.ExitCode, outcome.TimedOut, YtDlpArgs.LastLines(outcome.Error, 50));
            }

            return failure;
        }

        public async Task<AvManifest> FetchManifestAsync(string videoIdOrUrl)
        {
            var url = VideoLink.WatchUrl(videoIdOrUrl);
            var manifest = await ReadAsync(url);

            return ManifestMapper.Map(manifest.Manifest);
        }

        private static async Task<(string Output, string Error)> CaptureAsync(string command)
        {
            var result = await OsService.RunUnixCommandWithResultAsync(command);
            return (result.Output, result.Error);
        }
    }
}
