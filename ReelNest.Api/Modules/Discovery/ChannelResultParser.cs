using System.Text.Json;
using System.Text.Json.Serialization;
using ReelNest.Api.Discovery.Contracts;

namespace ReelNest.Api.Discovery
{
    /// <summary>
    /// Turns one line of <c>yt-dlp --flat-playlist --dump-json</c> channel search output into a channel result.
    /// yt-dlp field names stay here.
    /// </summary>
    internal static class ChannelResultParser
    {
        private const string ChannelUrl = "https://www.youtube.com/channel/";

        /// <summary>Returns null for blank, malformed or incomplete (no id or name) lines and for anything but a channel.</summary>
        public static ChannelResult? Parse(string line)
        {
            if (string.IsNullOrWhiteSpace(line))
            {
                return null;
            }

            try
            {
                var entry = JsonSerializer.Deserialize<Entry>(line);
                // Playlists are youtube:tab entries too; only a /channel URL is a channel.
                if (entry is null || entry.IeKey != "YoutubeTab"
                    || string.IsNullOrWhiteSpace(entry.Id) || string.IsNullOrWhiteSpace(entry.Title)
                    || entry.Url?.StartsWith(ChannelUrl, StringComparison.Ordinal) != true)
                {
                    return null;
                }

                return new ChannelResult
                {
                    Id = entry.Id,
                    Title = entry.Title.Trim(),
                    Handle = entry.UploaderId,
                    Followers = entry.FollowerCount,
                    Verified = entry.IsVerified ?? false,
                    Description = entry.Description,
                    Thumbnail = WithScheme(entry.Thumbnails?.MinBy(thumbnail => thumbnail.Width)?.Url),
                    WebpageUrl = entry.WebpageUrl ?? entry.Url,
                };
            }
            catch (JsonException)
            {
                return null;
            }
        }

        /// <summary>Some avatars come as <c>//yt3.ggpht.com/...</c>.</summary>
        private static string? WithScheme(string? url) =>
            url?.StartsWith("//", StringComparison.Ordinal) == true ? "https:" + url : url;

        private sealed record Entry(
            [property: JsonPropertyName("ie_key")] string? IeKey,
            [property: JsonPropertyName("id")] string? Id,
            [property: JsonPropertyName("title")] string? Title,
            [property: JsonPropertyName("uploader_id")] string? UploaderId,
            [property: JsonPropertyName("channel_follower_count")] long? FollowerCount,
            [property: JsonPropertyName("channel_is_verified")] bool? IsVerified,
            [property: JsonPropertyName("description")] string? Description,
            [property: JsonPropertyName("url")] string? Url,
            [property: JsonPropertyName("webpage_url")] string? WebpageUrl,
            [property: JsonPropertyName("thumbnails")] IReadOnlyList<Thumbnail>? Thumbnails);

        private sealed record Thumbnail(
            [property: JsonPropertyName("url")] string? Url,
            [property: JsonPropertyName("width")] int? Width);
    }
}
