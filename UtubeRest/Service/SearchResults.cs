using UtubeRest.ViewModel;

namespace UtubeRest.Service
{
    /// <summary>The results of one search, taken line by line as they arrive.</summary>
    internal sealed class SearchResults
    {
        private readonly HashSet<string> _listedIds = new(StringComparer.Ordinal);

        private readonly SearchFilter _filter;
        private readonly bool _needsDuration;

        public SearchResults(SearchFilter? filter = null, SourceFilter? source = null)
        {
            _filter = filter ?? SearchFilter.Create();
            _needsDuration = source?.HasLength ?? false;
        }

        /// <summary>Returns the result to list for this line, or null when there is none.</summary>
        public SearchResult? Accept(string line)
        {
            var result = SearchResultParser.Parse(line);

            return result is not null
                && (!_needsDuration || result.Duration is not null)
                && _filter.Matches(result)
                && _listedIds.Add(result.Id) ? result : null;
        }
    }
}
