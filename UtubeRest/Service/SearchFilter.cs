using System.Text.RegularExpressions;
using UtubeRest.ViewModel;

namespace UtubeRest.Service
{
    /// <summary>The local filter of one search, applied to received results.</summary>
    public sealed class SearchFilter
    {
        private int? _minDuration;
        private int? _maxDuration;
        private long? _minViews;
        private Regex? _title;

        public bool HasDuration => _minDuration is not null || _maxDuration is not null;

        public bool HasViews => _minViews is not null;

        public static SearchFilter Create(int? minDuration = null, int? maxDuration = null, long? minViews = null, string? title = null)
        {
            if (minDuration < 0 || maxDuration < 0 || minViews < 0)
            {
                throw new ArgumentException("Duration and views cannot be negative.");
            }

            if (minDuration > maxDuration)
            {
                throw new ArgumentException("Minimum duration is above the maximum.");
            }

            return new() { _minDuration = minDuration, _maxDuration = maxDuration, _minViews = minViews, _title = ToTitlePattern(title) };
        }

        /// <summary>An unknown duration or view count never passes a filter on it.</summary>
        public bool Matches(SearchResult result) =>
            (_minDuration is null || result.Duration >= _minDuration)
            && (_maxDuration is null || result.Duration <= _maxDuration)
            && (_minViews is null || result.ViewCount >= _minViews)
            && MatchesTitle(result.Title);

        /// <summary>The title filter alone; a playlist search has no other local filter.</summary>
        public bool MatchesTitle(string title) => _title is null || _title.IsMatch(title);

        /// <summary><c>/.../</c> is a regex, anything else is text the title contains.</summary>
        private static Regex? ToTitlePattern(string? title)
        {
            if (string.IsNullOrWhiteSpace(title))
            {
                return null;
            }

            var pattern = title.Length > 2 && title.StartsWith('/') && title.EndsWith('/')
                ? title[1..^1]
                : Regex.Escape(title);

            // NonBacktracking: the pattern is user input and must not be able to hang the server.
            try
            {
                return new Regex(pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.NonBacktracking);
            }
            catch (Exception ex) when (ex is ArgumentException or NotSupportedException)
            {
                throw new ArgumentException($"Unsupported title regex: {ex.Message}");
            }
        }
    }
}
