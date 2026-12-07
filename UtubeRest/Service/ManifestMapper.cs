using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using UtubeRest.ViewModel;

namespace UtubeRest.Service
{
    /// <summary>Turns a <c>yt-dlp</c> manifest into the manifest we offer: audio-only and video-only formats that can be downloaded.</summary>
    internal static class ManifestMapper
    {
        public static AvManifest Map(AvYtManifest manifest)
        {
            return new AvManifest
            {
                Id = manifest.Id,
                Title = manifest.Title,
                Channel = manifest.Channel,
                Uploader = manifest.Uploader,
                Thumbnail = manifest.Thumbnail,
                ViewCount = manifest.ViewCount,
                Duration = manifest.Duration,
                UploadDate = ParseUploadDate(manifest.UploadDateRaw),
                Description = manifest.Description ?? string.Empty,
                Keywords = manifest.Tags ?? [],
                AudioStreams = (manifest.Formats ?? [])
                    .Where(IsAudioOnlyFormat)
                    .Select(MapAudioStream)
                    .ToList(),
                VideoStreams = (manifest.Formats ?? [])
                    .Where(IsVideoOnlyFormat)
                    .Select(MapVideoStream)
                    .ToList(),
            };
        }

        private static bool IsAudioOnlyFormat(AvYtFormatManifest format)
        {
            return HasDownloadUrl(format) && !IsNone(format.Acodec) && IsNone(format.Vcodec);
        }

        private static bool IsVideoOnlyFormat(AvYtFormatManifest format)
        {
            return HasDownloadUrl(format) && !IsNone(format.Vcodec) && IsNone(format.Acodec);
        }

        private static bool HasDownloadUrl(AvYtFormatManifest format)
        {
            return !string.IsNullOrWhiteSpace(format.Url);
        }

        internal static bool IsNone(string? codec)
        {
            return string.IsNullOrWhiteSpace(codec) || string.Equals(codec, "none", StringComparison.OrdinalIgnoreCase);
        }

        private static AudioAvStream MapAudioStream(AvYtFormatManifest format)
        {
            return new AudioAvStream
            {
                HashId = ComputeHash(format.Url ?? format.FormatId),
                FormatId = format.FormatId,
                FormatNote = format.FormatNote,
                Url = format.Url ?? string.Empty,
                Container = format.Container ?? format.Ext ?? string.Empty,
                Size = FormatFileSize(format.Filesize) ?? FormatFileSize(format.FilesizeApprox) ?? string.Empty,
                Bitrate = FormatBitrate(format.Abr, format.Tbr),
                AudioCodec = format.Acodec ?? string.Empty,
                AudioLanguage = format.Language,
                IsAudioLanguageDefault = (format.LanguagePreference == 10).ToString(),
            };
        }

        private static VideoAvStream MapVideoStream(AvYtFormatManifest format)
        {
            return new VideoAvStream
            {
                HashId = ComputeHash(format.Url ?? format.FormatId),
                FormatId = format.FormatId,
                FormatNote = format.FormatNote,
                Url = format.Url ?? string.Empty,
                Container = format.Container ?? format.Ext ?? string.Empty,
                Size = FormatFileSize(format.Filesize) ?? FormatFileSize(format.FilesizeApprox) ?? string.Empty,
                Bitrate = FormatBitrate(format.Vbr, format.Tbr),
                VideoCodec = format.Vcodec ?? string.Empty,
                VideoQuality = format.FormatNote ?? format.FormatDescription ?? string.Empty,
                VideoResolution = format.Resolution ?? BuildResolution(format.Width, format.Height),
            };
        }

        private static string ComputeHash(string input)
        {
            return BitConverter.ToString(SHA256.HashData(Encoding.UTF8.GetBytes(input))).Replace("-", string.Empty);
        }

        private static string? FormatFileSize(object? value)
        {
            if (value is null)
            {
                return null;
            }

            if (value is long longValue)
            {
                return FormatFileSize(longValue);
            }

            if (value is int intValue)
            {
                return FormatFileSize(intValue);
            }

            if (value is JsonElement jsonElement)
            {
                if (jsonElement.ValueKind == JsonValueKind.Number && jsonElement.TryGetInt64(out var elementLong))
                {
                    return FormatFileSize(elementLong);
                }
            }

            if (long.TryParse(value.ToString(), out var parsed))
            {
                return FormatFileSize(parsed);
            }

            return null;
        }

        private static string FormatFileSize(long bytes)
        {
            string[] units = ["B", "KB", "MB", "GB", "TB"];
            double size = bytes;
            var unitIndex = 0;

            while (size >= 1024 && unitIndex < units.Length - 1)
            {
                size /= 1024;
                unitIndex++;
            }

            return $"{size:0.#} {units[unitIndex]}";
        }

        internal static string FormatBitrate(float? primary, object? fallback)
        {
            if (primary.HasValue && primary.Value > 0)
            {
                return $"{primary.Value:0.#} kbps";
            }

            if (fallback is JsonElement jsonElement && jsonElement.ValueKind == JsonValueKind.Number && jsonElement.TryGetDouble(out var doubleValue))
            {
                return $"{doubleValue:0.#} kbps";
            }

            if (fallback is double fallbackDouble && fallbackDouble > 0)
            {
                return $"{fallbackDouble:0.#} kbps";
            }

            if (fallback is float fallbackFloat && fallbackFloat > 0)
            {
                return $"{fallbackFloat:0.#} kbps";
            }

            if (fallback is string fallbackString && double.TryParse(fallbackString, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed))
            {
                return $"{parsed:0.#} kbps";
            }

            return string.Empty;
        }

        internal static string BuildResolution(int? width, int? height)
        {
            if (width.HasValue && height.HasValue)
            {
                return $"{width}x{height}";
            }

            return string.Empty;
        }

        private static DateTimeOffset ParseUploadDate(string? rawUploadDate)
        {
            if (!string.IsNullOrWhiteSpace(rawUploadDate)
                && DateTime.TryParseExact(rawUploadDate, "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var parsedDate))
            {
                return new DateTimeOffset(parsedDate, TimeSpan.Zero);
            }

            return DateTimeOffset.MinValue;
        }
    }
}
