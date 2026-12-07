using UtubeRest.ViewModel;

namespace UtubeRest.Service
{
    /// <summary>The results of one search, taken line by line as they arrive.</summary>
    internal sealed class SearchResults
    {
        private readonly HashSet<string> _listedIds = new(StringComparer.Ordinal);

        /// <summary>Returns the result to list for this line, or null when there is none.</summary>
        private readonly SearchFilter _filter;

        public SearchResults(SearchFilter? filter = null)
        {
            _filter = filter ?? SearchFilter.Create();
        }

        public SearchResult? Accept(string line)
        {
            var result = SearchResultParser.Parse(line);

            return result is not null && _filter.Matches(result) && _listedIds.Add(result.Id) ? result : null;
        }
    }
}
