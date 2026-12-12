using System.Text.RegularExpressions;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using UtubeRest.Options;
using UtubeRest.ViewModel;
using static UtubeRest.Service.ManifestMapper;

namespace UtubeRest.Service
{
    public class YtService : OsService
    {
        private static readonly JsonSerializerOptions SearchJsonOptions = new()
        {
            PropertyNameCaseInsensitive = true,
        };

        private readonly YtDlpOptions _ytDlpOptions;
        private readonly StorageOptions _storageOptions;
        private readonly ILogger<YtService> _logger;

        public YtService(IOptions<YtDlpOptions> ytDlpOptions, IOptions<StorageOptions> storageOptions, ILogger<YtService> logger)
        {
            _ytDlpOptions = ytDlpOptions.Value;
            _storageOptions = storageOptions.Value;
            _logger = logger;
        }

        public string GetCookiesParameterPublic()
        {
            if (_ytDlpOptions.UseCookies && !string.IsNullOrEmpty(_ytDlpOptions.CookiesFilePath))
            {
                if (File.Exists(_ytDlpOptions.CookiesFilePath))
                {
                    return $"--cookies {_ytDlpOptions.CookiesFilePath}";
                }
                else
                {
                    Console.WriteLine($"Warning: Cookies file not found at {_ytDlpOptions.CookiesFilePath}");
                }
            }
            return string.Empty;
        }

        public async Task<AvYtManifest> GetAvManifestAsync(string url) => (await ReadManifestAsync(url)).Manifest;

        /// <summary>The manifest of one video, parsed and as <c>yt-dlp</c> wrote it.</summary>
        private async Task<(AvYtManifest Manifest, string Raw)> ReadManifestAsync(string url)
        {
            var ytDlpVideoManifestCommand = ManifestCommand.Build(url, BuildManifestArgs());
            var (ytDlpManifest, errorOutput) = await RunCommandCaptureAsync(ytDlpVideoManifestCommand);

            if (string.IsNullOrWhiteSpace(ytDlpManifest))
            {
                throw new InvalidOperationException($"yt-dlp returned no manifest output. {errorOutput}".Trim());
            }

            var ytManifestObject = JsonSerializer.Deserialize<AvYtManifest>(ytDlpManifest, SearchJsonOptions);
            if (ytManifestObject is null)
            {
                throw new InvalidOperationException("yt-dlp manifest output could not be deserialized.");
            }

            return (ytManifestObject, ytDlpManifest);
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
            var cmd = SearchCommand.Build(query, count, BuildCommonArgsSimple(), source);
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
            var cmd = SearchCommand.BuildPlaylistSearch(query, count, BuildCommonArgsSimple());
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
            var cmd = PlaylistCommand.Build(playlistId, count, BuildCommonArgsSimple());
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
            var cmd = SearchCommand.BuildChannelSearch(query, count, BuildCommonArgsSimple());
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
            var cmd = ChannelCommand.Build(channelId, count, BuildCommonArgsSimple(), phrase);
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
            var cmd = link.Build(count, BuildCommonArgsSimple());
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
            var outcome = await RunUnixCommandStreamingAsync(
                cmd,
                onLine,
                cancellationToken: cancellationToken,
                timeout: _ytDlpOptions.SearchTimeLimit());

            var failure = SearchFailure.From(outcome.ExitCode, outcome.Error, outcome.TimedOut);
            if (failure is not null)
            {
                _logger.LogWarning(
                    "{What} failed ({Kind}), exit code {ExitCode}, timed out {TimedOut}. Last yt-dlp stderr lines:\n{Stderr}",
                    what, failure.Kind, outcome.ExitCode, outcome.TimedOut, LastLines(outcome.Error, 50));
            }

            return failure;
        }

        private static string LastLines(string text, int count) =>
            string.Join('\n', text.Split('\n', StringSplitOptions.RemoveEmptyEntries).TakeLast(count));

        public async Task<AvManifest> FetchManifestAsync(string videoIdOrUrl)
        {
            var url = VideoLink.WatchUrl(videoIdOrUrl);
            var manifest = await GetAvManifestAsync(url);

            return ManifestMapper.Map(manifest);
        }

        public async Task DownloadSelectedStreamsAsync(
            string videoIdOrUrl,
            string? videoFormatId,
            string? audioFormatId,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(videoFormatId) && string.IsNullOrWhiteSpace(audioFormatId))
            {
                throw new ArgumentException("At least one format ID is required.");
            }

            var url = VideoLink.WatchUrl(videoIdOrUrl);
            var (manifest, rawManifest) = await ReadManifestAsync(url);
            var outputTemplate = BuildOutputTemplate(manifest, videoFormatId, audioFormatId);
            var formatSelector = BuildFormatSelector(videoFormatId, audioFormatId);
            var jsRuntime = "--js-runtime node";

            var command = $"yt-dlp {jsRuntime} {BuildCommonArgs()} -f {ShellQuote(formatSelector)} -o {ShellQuote(outputTemplate)} {ShellQuote(url)}".Trim();
            var output = new StringBuilder();
            var timeLimit = _ytDlpOptions.DownloadTimeLimit();

            // Streamed so a timeout or a cancel interrupts yt-dlp first and it can save its cookies (R21).
            var outcome = await RunUnixCommandStreamingAsync(
                command,
                line =>
                {
                    output.AppendLine(line);
                    return Task.CompletedTask;
                },
                cancellationToken: cancellationToken,
                timeout: timeLimit);

            if (outcome.TimedOut || outcome.ExitCode != 0)
            {
                throw DownloadFailure(url, outcome, timeLimit);
            }

            if (output.Length > 0)
            {
                _logger.LogInformation(
                    "yt-dlp completed for {VideoIdOrUrl} with video format {VideoFormatId} and audio format {AudioFormatId}:{NewLine}{Output}",
                    videoIdOrUrl,
                    videoFormatId,
                    audioFormatId,
                    Environment.NewLine,
                    output.ToString());
            }

            await WriteInfoFilesAsync(manifest, rawManifest);
        }

        /// <summary>Why a download ended without its file: the time limit (with the setting that raises it) or yt-dlp's own error.</summary>
        public static Exception DownloadFailure(string url, CommandOutcome outcome, TimeSpan timeLimit)
        {
            var stderr = LastLines(outcome.Error, 20);
            return outcome.TimedOut
                ? new TimeoutException(
                    $"yt-dlp download of {url} timed out after {timeLimit.TotalMinutes:0} minutes; raise YtDlp:DownloadTimeoutSeconds or YtDlp:RateLimit. {stderr}".Trim())
                : new InvalidOperationException($"yt-dlp download failed for {url}, exit code {outcome.ExitCode}. {stderr}".Trim());
        }

        /// <summary>The media is already there, so a failed write is only logged.</summary>
        private async Task WriteInfoFilesAsync(AvYtManifest manifest, string rawManifest)
        {
            var folder = VideoFolder(_storageOptions.DownloadsRoot, manifest.Id);
            try
            {
                await InfoFiles.WriteAsync(folder, manifest.Title, manifest.Description, rawManifest);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                _logger.LogWarning(ex, "Could not write the info files in {Folder}", folder);
            }
        }

        private string BuildCommonArgs()
        {
            var sb = new StringBuilder();

            if (_ytDlpOptions.UseCookies && !string.IsNullOrEmpty(_ytDlpOptions.CookiesFilePath) && File.Exists(_ytDlpOptions.CookiesFilePath))
                sb.Append($" --cookies \"{_ytDlpOptions.CookiesFilePath}\"");

            if (!string.IsNullOrWhiteSpace(_ytDlpOptions.UserAgent))
                sb.Append($" --user-agent \"{_ytDlpOptions.UserAgent}\"");

            if (!string.IsNullOrWhiteSpace(_ytDlpOptions.RateLimit))
                sb.Append($" --rate-limit {_ytDlpOptions.RateLimit}");

            if (_ytDlpOptions.SleepRequestsSeconds > 0)
                sb.Append($" --sleep-requests {_ytDlpOptions.SleepRequestsSeconds}");
                //sb.Append($" --sleep-requests {_ytDlpOptions.SleepRequestsSeconds} --max-sleep-interval {_ytDlpOptions.MaxSleepIntervalSeconds}");

            if (!string.IsNullOrWhiteSpace(_ytDlpOptions.ExtractorArgs))
                sb.Append($" --extractor-args {ShellQuote(_ytDlpOptions.ExtractorArgs)}");

            if (_ytDlpOptions.Retries > 0)
                sb.Append($" --retries {_ytDlpOptions.Retries}");

            if (_ytDlpOptions.FragmentRetries > 0)
                sb.Append($" --fragment-retries {_ytDlpOptions.FragmentRetries}");

            return sb.ToString();
        }


        private string BuildCommonArgsSimple()
        {
            var sb = new StringBuilder();

            if (_ytDlpOptions.UseCookies && !string.IsNullOrEmpty(_ytDlpOptions.CookiesFilePath) && File.Exists(_ytDlpOptions.CookiesFilePath))
                sb.Append($" --cookies {ShellQuote(_ytDlpOptions.CookiesFilePath)}");

            //if (!string.IsNullOrWhiteSpace(_ytDlpOptions.UserAgent))
            //    sb.Append($" --user-agent \"{_ytDlpOptions.UserAgent}\"");

            return sb.ToString();
        }

        private static string BuildFormatSelector(string? videoFormatId, string? audioFormatId)
        {
            if (!string.IsNullOrWhiteSpace(videoFormatId) && !string.IsNullOrWhiteSpace(audioFormatId))
            {
                return $"{videoFormatId}+{audioFormatId}";
            }

            if (!string.IsNullOrWhiteSpace(videoFormatId))
            {
                return videoFormatId;
            }

            return audioFormatId!;
        }

        /// <summary>The folder a download goes to and the <c>yt-dlp</c> output template inside it (R25); creates nothing.</summary>
        internal static (string Directory, string Template) OutputLocation(string downloadsRoot, AvYtManifest manifest, string? videoFormatId, string? audioFormatId)
        {
            var videoFormat = FindFormat(manifest, videoFormatId);
            var audioFormat = FindFormat(manifest, audioFormatId);
            var folderKind = GetFolderKind(videoFormatId, audioFormatId);
            // The format id keeps formats with the same label apart (R35).
            var video = $"{BuildVideoQualityLabel(videoFormat)}-{videoFormatId}";
            var audio = $"{BuildAudioQualityLabel(audioFormat)}-{audioFormatId}";
            var qualityFolder = GetQualityFolderName(video, audio, folderKind);
            var outputDirectory = Path.Combine(VideoFolder(downloadsRoot, manifest.Id), folderKind, qualityFolder);

            return (outputDirectory, Path.Combine(outputDirectory, "%(title)s.[%(id)s].%(ext)s").Replace('\\', '/'));
        }

        /// <summary>The video folder: named by the video id, unchanged (R32).</summary>
        internal static string VideoFolder(string downloadsRoot, string videoId) =>
            Regex.IsMatch(videoId, @"^[A-Za-z0-9_-]+\z")
                ? Path.Combine(downloadsRoot, videoId)
                : throw new InvalidOperationException($"Unexpected video id from yt-dlp: {videoId}");

        private string BuildOutputTemplate(AvYtManifest manifest, string? videoFormatId, string? audioFormatId)
        {
            var location = OutputLocation(_storageOptions.DownloadsRoot, manifest, videoFormatId, audioFormatId);
            Directory.CreateDirectory(location.Directory);

            return location.Template;
        }

        private static AvYtFormatManifest? FindFormat(AvYtManifest manifest, string? formatId)
        {
            if (string.IsNullOrWhiteSpace(formatId))
            {
                return null;
            }

            return (manifest.Formats ?? []).FirstOrDefault(format => string.Equals(format.FormatId, formatId, StringComparison.Ordinal));
        }

        private static string GetFolderKind(string? videoFormatId, string? audioFormatId)
        {
            if (!string.IsNullOrWhiteSpace(videoFormatId) && !string.IsNullOrWhiteSpace(audioFormatId))
            {
                return "merge";
            }

            if (!string.IsNullOrWhiteSpace(videoFormatId))
            {
                return "video";
            }

            return "audio";
        }

        private static string GetQualityFolderName(string video, string audio, string folderKind)
        {
            return folderKind switch
            {
                "merge" => SanitizePathSegment($"{video}+{audio}", "selected-quality"),
                "video" => SanitizePathSegment(video, "video-quality"),
                _ => SanitizePathSegment(audio, "audio-quality"),
            };
        }

        private static string BuildVideoQualityLabel(AvYtFormatManifest? format)
        {
            if (format is null)
            {
                return "video";
            }

            var parts = new List<string>();
            var quality = FirstNonEmpty(format.FormatNote, format.Resolution, BuildResolution(format.Width, format.Height));
            if (!string.IsNullOrWhiteSpace(quality))
            {
                parts.Add(quality);
            }

            if (format.Fps.HasValue && format.Fps.Value > 0)
            {
                parts.Add($"{format.Fps.Value:0}fps");
            }

            var codec = HumanizeVideoCodec(format.Vcodec);
            if (!string.IsNullOrWhiteSpace(codec))
            {
                parts.Add(codec);
            }

            return string.Join('-', parts.Where(static part => !string.IsNullOrWhiteSpace(part)));
        }

        private static string BuildAudioQualityLabel(AvYtFormatManifest? format)
        {
            if (format is null)
            {
                return "audio";
            }

            var parts = new List<string>();
            var quality = FirstNonEmpty(format.FormatNote, FormatBitrate(format.Abr, format.Tbr));
            if (!string.IsNullOrWhiteSpace(quality))
            {
                parts.Add(quality);
            }

            var codec = HumanizeAudioCodec(format.Acodec);
            if (!string.IsNullOrWhiteSpace(codec))
            {
                parts.Add(codec);
            }

            if (!string.IsNullOrWhiteSpace(format.Language))
            {
                parts.Add(format.Language);
            }

            return string.Join('-', parts.Where(static part => !string.IsNullOrWhiteSpace(part)));
        }

        private static string? FirstNonEmpty(params string?[] values)
        {
            return values.FirstOrDefault(static value => !string.IsNullOrWhiteSpace(value));
        }

        private static string HumanizeVideoCodec(string? codec)
        {
            if (string.IsNullOrWhiteSpace(codec) || IsNone(codec))
            {
                return string.Empty;
            }

            if (codec.StartsWith("avc1", StringComparison.OrdinalIgnoreCase))
            {
                return "h264";
            }

            if (codec.StartsWith("av01", StringComparison.OrdinalIgnoreCase))
            {
                return "av1";
            }

            if (codec.StartsWith("vp9", StringComparison.OrdinalIgnoreCase))
            {
                return "vp9";
            }

            if (codec.StartsWith("vp8", StringComparison.OrdinalIgnoreCase))
            {
                return "vp8";
            }

            return codec;
        }

        private static string HumanizeAudioCodec(string? codec)
        {
            if (string.IsNullOrWhiteSpace(codec) || IsNone(codec))
            {
                return string.Empty;
            }

            if (codec.StartsWith("mp4a", StringComparison.OrdinalIgnoreCase))
            {
                return "aac";
            }

            if (codec.StartsWith("opus", StringComparison.OrdinalIgnoreCase))
            {
                return "opus";
            }

            if (codec.StartsWith("vorbis", StringComparison.OrdinalIgnoreCase))
            {
                return "vorbis";
            }

            return codec;
        }

        private static string SanitizePathSegment(string? value, string fallback)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return fallback;
            }

            var sanitized = value.Trim();
            sanitized = sanitized.Replace('/', '-').Replace('\\', '-');
            sanitized = sanitized.Replace(':', '-').Replace('*', '-').Replace('?', '-');
            sanitized = sanitized.Replace('"', '-').Replace('<', '-').Replace('>', '-').Replace('|', '-');
            sanitized = Regex.Replace(sanitized, @"\s+", "-");
            sanitized = Regex.Replace(sanitized, "-{2,}", "-").Trim('-');

            return string.IsNullOrWhiteSpace(sanitized) ? fallback : sanitized;
        }

        private string BuildManifestArgs()
        {
            var sb = new StringBuilder();

            if (_ytDlpOptions.UseCookies && !string.IsNullOrEmpty(_ytDlpOptions.CookiesFilePath) && File.Exists(_ytDlpOptions.CookiesFilePath))
                sb.Append($" --cookies {ShellQuote(_ytDlpOptions.CookiesFilePath)}");

            if (!string.IsNullOrWhiteSpace(_ytDlpOptions.UserAgent))
                sb.Append($" --user-agent {ShellQuote(_ytDlpOptions.UserAgent)}");

            if (!string.IsNullOrWhiteSpace(_ytDlpOptions.ExtractorArgs))
                sb.Append($" --extractor-args {ShellQuote(_ytDlpOptions.ExtractorArgs)}");

            return sb.ToString();
        }

        private async Task<(string Output, string Error)> RunCommandCaptureAsync(string command, CancellationToken cancellationToken = default)
        {
            var result = await RunUnixCommandWithResultAsync(command, cancellationToken);
            return (result.Output, result.Error);
        }

        internal static string ShellQuote(string value)
        {
            return $"'{value.Replace("'", "'\"'\"'")}'";
        }
    }
}
