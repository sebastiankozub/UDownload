using UtubeRest.ViewModel;

namespace UtubeRest.Service
{
    /// <summary>
    /// The results of one playlist or channel search, taken line by line as they arrive:
    /// title filter only, each result once (R7, R16).
    /// </summary>
    internal abstract class TabResults<T> where T : class, ITabResult
    {
        private readonly HashSet<string> _listedIds = new(StringComparer.Ordinal);
        private readonly SearchFilter _filter;
        private readonly Func<string, T?> _parse;

        protected TabResults(Func<string, T?> parse, SearchFilter? filter)
        {
            _parse = parse;
            _filter = filter ?? SearchFilter.Create();
        }

        /// <summary>Returns the result to list for this line, or null when there is none.</summary>
        public T? Accept(string line)
        {
            var result = _parse(line);

            return result is not null
                && _filter.MatchesTitle(result.Title)
                && _listedIds.Add(result.Id) ? result : null;
        }
    }

    /// <summary>The results of one playlist search.</summary>
    internal sealed class PlaylistResults(SearchFilter? filter = null)
        : TabResults<PlaylistResult>(PlaylistResultParser.Parse, filter);

    /// <summary>The results of one channel search; the title filter matches the channel name.</summary>
    internal sealed class ChannelResults(SearchFilter? filter = null)
        : TabResults<ChannelResult>(ChannelResultParser.Parse, filter);
}
