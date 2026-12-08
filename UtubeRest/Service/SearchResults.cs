using UtubeRest.ViewModel;

namespace UtubeRest.Service
{
    /// <summary>The results of one search, taken line by line as they arrive.</summary>
    internal sealed class SearchResults
    {
        private readonly HashSet<string> _listedIds = new(StringComparer.Ordinal);

        private readonly SearchFilter _filter;
        private readonly bool _needsDuration;
        private bool _countRead;
        private readonly int? _limit;

        /// <param name="limit">How many results to list at most; lines after that give none.</param>
        public SearchResults(SearchFilter? filter = null, SourceFilter? source = null, int? limit = null, bool needsDuration = false)
        {
            _filter = filter ?? SearchFilter.Create();
            _needsDuration = needsDuration || (source?.HasLength ?? false);
            _limit = limit;
        }

        /// <summary>True once the limit is listed: the rest of the listing can be stopped.</summary>
        public bool IsFull => _listedIds.Count >= _limit;

        /// <summary>The number of videos of the listed playlist, as the first line says it; meaningless for a search.</summary>
        public int? PlaylistCount { get; private set; }

        /// <summary>Returns the result to list for this line, or null when there is none.</summary>
        public SearchResult? Accept(string line)
        {
            // Every line of a listing carries the same count (or none), so only the first is read twice.
            if (!_countRead && !string.IsNullOrWhiteSpace(line))
            {
                PlaylistCount = SearchResultParser.ReadPlaylistCount(line);
                _countRead = true;
            }

            if (IsFull)
            {
                return null;
            }

            var result = SearchResultParser.Parse(line);

            return result is not null
                && (!_needsDuration || result.Duration is not null)
                && _filter.Matches(result)
                && _listedIds.Add(result.Id) ? result : null;
        }
    }
}
