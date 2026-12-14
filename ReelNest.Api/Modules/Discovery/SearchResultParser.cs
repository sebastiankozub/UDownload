using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using ReelNest.Api.Discovery.Contracts;

namespace ReelNest.Api.Discovery
{
    /// <summary>
    /// Turns one line of <c>yt-dlp --flat-playlist --dump-json</c> search output into a search result.
    /// yt-dlp field names stay here.
    /// </summary>
    internal static class SearchResultParser
    {
        /// <summary>Returns null for blank, malformed or incomplete (no id or title) lines
        /// and for playlists and channels.</summary>
        public static SearchResult? Parse(string line)
        {
            if (string.IsNullOrWhiteSpace(line))
            {
                return null;
            }

            try
            {
                var entry = JsonSerializer.Deserialize<Entry>(line);
                if (entry is null || string.IsNullOrWhiteSpace(entry.Id) || string.IsNullOrWhiteSpace(entry.Title)
                    || entry.IeKey == "YoutubeTab")
                {
                    return null;
                }

                var uploadDate = ParseDate(entry.UploadDate);

                return new SearchResult
                {
                    Id = entry.Id,
                    Title = entry.Title,
                    Duration = (int?)entry.Duration,
                    Uploader = entry.Uploader,
                    Channel = entry.Channel,
                    ChannelUrl = entry.ChannelUrl,
                    ChannelVerified = entry.ChannelIsVerified ?? false,
                    ViewCount = (long?)entry.ViewCount,
                    WebpageUrl = entry.WebpageUrl ?? $"https://www.youtube.com/watch?v={entry.Id}",
                    Thumbnail = entry.Thumbnails?.MinBy(thumbnail => thumbnail.Width)?.Url,
                    UploadDate = uploadDate,
                    // Flat mode only knows "2 years ago".
                    DateIsApproximate = uploadDate is not null,
                    LiveStatus = ToLiveStatus(entry.LiveStatus),
                    Description = entry.Description,
                };
            }
            catch (JsonException)
            {
                return null;
            }
        }

        /// <summary>How many videos the listed playlist has, or null when the line does not say.
        /// On a search line it is only the count that was asked for.</summary>
        public static int? ReadPlaylistCount(string line)
        {
            try
            {
                return string.IsNullOrWhiteSpace(line) ? null : (int?)JsonSerializer.Deserialize<Entry>(line)?.PlaylistCount;
            }
            catch (JsonException)
            {
                return null;
            }
        }

        private static string? ToLiveStatus(string? value) => value switch
        {
            "is_live" => "live",
            "is_upcoming" => "upcoming",
            "was_live" or "post_live" => "was_live",
            _ => null,
        };

        private static DateOnly? ParseDate(string? value) =>
            DateOnly.TryParseExact(value, "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
                ? date
                : null;

        private sealed record Entry(
            [property: JsonPropertyName("ie_key")] string? IeKey,
            [property: JsonPropertyName("id")] string? Id,
            [property: JsonPropertyName("title")] string? Title,
            [property: JsonPropertyName("duration")] double? Duration,
            [property: JsonPropertyName("uploader")] string? Uploader,
            [property: JsonPropertyName("channel")] string? Channel,
            [property: JsonPropertyName("channel_url")] string? ChannelUrl,
            [property: JsonPropertyName("channel_is_verified")] bool? ChannelIsVerified,
            [property: JsonPropertyName("view_count")] double? ViewCount,
            [property: JsonPropertyName("webpage_url")] string? WebpageUrl,
            [property: JsonPropertyName("upload_date")] string? UploadDate,
            [property: JsonPropertyName("live_status")] string? LiveStatus,
            [property: JsonPropertyName("description")] string? Description,
            [property: JsonPropertyName("thumbnails")] IReadOnlyList<Thumbnail>? Thumbnails,
            [property: JsonPropertyName("playlist_count")] double? PlaylistCount = null);

        private sealed record Thumbnail(
            [property: JsonPropertyName("url")] string? Url,
            [property: JsonPropertyName("width")] int? Width);
    }
}
