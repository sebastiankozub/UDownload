using System.Text.Json;
using System.Text.Json.Serialization;
using ReelNest.Api.Discovery.Contracts;

namespace ReelNest.Api.Discovery
{
    /// <summary>
    /// Turns one line of <c>yt-dlp --flat-playlist --dump-json</c> playlist search output into a playlist result.
    /// yt-dlp field names stay here.
    /// </summary>
    internal static class PlaylistResultParser
    {
        private const string PlaylistUrl = "https://www.youtube.com/playlist?list=";

        /// <summary>Returns null for blank, malformed or incomplete (no id or title) lines and for anything but a playlist.</summary>
        public static PlaylistResult? Parse(string line)
        {
            if (string.IsNullOrWhiteSpace(line))
            {
                return null;
            }

            try
            {
                var entry = JsonSerializer.Deserialize<Entry>(line);
                // Channels and radio mixes are youtube:tab entries too; only a /playlist URL opens by id.
                if (entry is null || entry.IeKey != "YoutubeTab"
                    || string.IsNullOrWhiteSpace(entry.Id) || string.IsNullOrWhiteSpace(entry.Title)
                    || entry.Url?.StartsWith(PlaylistUrl, StringComparison.Ordinal) != true)
                {
                    return null;
                }

                return new PlaylistResult
                {
                    Id = entry.Id,
                    Title = entry.Title,
                    Channel = entry.Channel,
                    ChannelUrl = entry.ChannelUrl,
                    Thumbnail = entry.Thumbnails?.MinBy(thumbnail => thumbnail.Width)?.Url,
                    WebpageUrl = entry.WebpageUrl ?? entry.Url,
                };
            }
            catch (JsonException)
            {
                return null;
            }
        }

        private sealed record Entry(
            [property: JsonPropertyName("ie_key")] string? IeKey,
            [property: JsonPropertyName("id")] string? Id,
            [property: JsonPropertyName("title")] string? Title,
            [property: JsonPropertyName("channel")] string? Channel,
            [property: JsonPropertyName("channel_url")] string? ChannelUrl,
            [property: JsonPropertyName("url")] string? Url,
            [property: JsonPropertyName("webpage_url")] string? WebpageUrl,
            [property: JsonPropertyName("thumbnails")] IReadOnlyList<Thumbnail>? Thumbnails);

        private sealed record Thumbnail(
            [property: JsonPropertyName("url")] string? Url,
            [property: JsonPropertyName("width")] int? Width);
    }
}
