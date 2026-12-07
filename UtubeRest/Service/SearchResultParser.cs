using System.Text.Json;
using UtubeRest.ViewModel;

namespace UtubeRest.Service
{
    /// <summary>
    /// Turns one line of <c>yt-dlp --dump-json</c> search output into a search result.
    /// yt-dlp field names stay here and in <see cref="SearchResult"/>'s JSON mapping.
    /// </summary>
    internal static class SearchResultParser
    {
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNameCaseInsensitive = true,
        };

        /// <summary>Returns null for blank, malformed or incomplete (no id or title) lines.</summary>
        public static SearchResult? Parse(string line)
        {
            if (string.IsNullOrWhiteSpace(line))
            {
                return null;
            }

            try
            {
                var result = JsonSerializer.Deserialize<SearchResult>(line, JsonOptions);
                if (result is null || string.IsNullOrWhiteSpace(result.Id) || string.IsNullOrWhiteSpace(result.Title))
                {
                    return null;
                }

                result.WebpageUrl ??= $"https://www.youtube.com/watch?v={result.Id}";
                return result;
            }
            catch (JsonException)
            {
                return null;
            }
        }
    }
}
