using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;
using ReelNest.Api.Acquisition.Contracts;
using ReelNest.Api.Discovery.Contracts;
using ReelNest.Api.Host;
using ReelNest.Api.YtDlp;
using static ReelNest.Api.Discovery.Contracts.ManifestFormat;

namespace ReelNest.Api.Acquisition
{
    /// <summary>Downloads a format selection through <c>yt-dlp</c> into the download layout (Acquisition's part of the old <c>YtService</c>).</summary>
    public class DownloadService
    {
        private readonly YtDlpOptions _ytDlpOptions;
        private readonly StorageOptions _storageOptions;
        private readonly IVideoManifests _manifests;
        private readonly DownloadJobs _downloadJobs;
        private readonly ILogger<DownloadService> _logger;

        public DownloadService(
            IOptions<YtDlpOptions> ytDlpOptions, IOptions<StorageOptions> storageOptions, IVideoManifests manifests, DownloadJobs downloadJobs,
            ILogger<DownloadService> logger)
        {
            _ytDlpOptions = ytDlpOptions.Value;
            _storageOptions = storageOptions.Value;
            _manifests = manifests;
            _downloadJobs = downloadJobs;
            _logger = logger;
        }

        public async Task DownloadSelectedStreamsAsync(
            string jobId,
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
            var (manifest, rawManifest) = await _manifests.ReadAsync(url);
            var outputTemplate = BuildOutputTemplate(manifest, videoFormatId, audioFormatId);
            var formatSelector = BuildFormatSelector(videoFormatId, audioFormatId);
            var command = DownloadCommand.Build(url, formatSelector, outputTemplate, YtDlpArgs.Download(_ytDlpOptions));
            var logLines = new DownloadLogLines();
            var timeLimit = _ytDlpOptions.DownloadTimeLimit();

            _logger.LogInformation("Running yt-dlp for download {JobId}: {Command}", jobId, command);

            // Streamed so a timeout or a cancel interrupts yt-dlp first and it can save its cookies (R21),
            // and so the log and the job's progress follow the download line by line (R94, R96).
            var outcome = await OsService.RunUnixCommandStreamingAsync(
                command,
                line =>
                {
                    _downloadJobs.Output(jobId, line);
                    return LogLine(jobId, line, logLines.Output(line));
                },
                line => LogLine(jobId, line, logLines.Error(line)),
                cancellationToken,
                timeLimit);

            if (outcome.TimedOut || outcome.ExitCode != 0)
            {
                throw DownloadFailure(url, outcome, timeLimit);
            }

            await WriteInfoFilesAsync(manifest, rawManifest);
        }

        private Task LogLine(string jobId, string line, LogLevel? level)
        {
            if (level is { } logLevel)
            {
                _logger.Log(logLevel, "yt-dlp {JobId}: {Line}", jobId, line);
            }

            return Task.CompletedTask;
        }

        /// <summary>Why a download ended without its file: the time limit (with the setting that raises it) or yt-dlp's own error.</summary>
        public static Exception DownloadFailure(string url, CommandOutcome outcome, TimeSpan timeLimit)
        {
            var stderr = YtDlpArgs.LastLines(outcome.Error, 20);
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
    }
}
