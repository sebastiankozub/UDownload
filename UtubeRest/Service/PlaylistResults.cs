using UtubeRest.ViewModel;

namespace UtubeRest.Service
{
    /// <summary>The results of one playlist search, taken line by line as they arrive.</summary>
    internal sealed class PlaylistResults
    {
        private readonly HashSet<string> _listedIds = new(StringComparer.Ordinal);
        private readonly SearchFilter _filter;

        public PlaylistResults(SearchFilter? filter = null)
        {
            _filter = filter ?? SearchFilter.Create();
        }

        /// <summary>Returns the playlist to list for this line, or null when there is none.</summary>
        public PlaylistResult? Accept(string line)
        {
            var result = PlaylistResultParser.Parse(line);

            return result is not null
                && _filter.MatchesTitle(result.Title)
                && _listedIds.Add(result.Id) ? result : null;
        }
    }
}
