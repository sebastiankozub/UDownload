using System.Text.RegularExpressions;
using Microsoft.AspNetCore.WebUtilities;

namespace UtubeRest.Service
{
    /// <summary>
    /// A pasted link, taken apart into a search phrase (with YouTube's <c>sp</c>), a playlist id,
    /// or a channel id (with a channel search phrase). <c>yt-dlp</c> only ever gets a URL rebuilt from these parts (R19).
    /// </summary>
    public sealed partial record PastedUrl(string Kind, string? Query = null, string? Sp = null, string? Id = null, string? Phrase = null)
    {
        public const string Search = "search";
        public const string Playlist = "playlist";
        public const string Channel = "channel";

        private const int MaxSpLength = 100;

        private static readonly HashSet<string> YouTubeHosts = new(StringComparer.OrdinalIgnoreCase)
        {
            "youtube.com", "www.youtube.com", "m.youtube.com",
        };

        /// <summary>YouTube hosts whose links come in later slices (paste-video, paste-mix-music).</summary>
        private static readonly HashSet<string> LaterHosts = new(StringComparer.OrdinalIgnoreCase)
        {
            "youtu.be", "music.youtube.com",
        };

        /// <summary>Throws <see cref="ArgumentException"/> for anything that is not a supported YouTube link (R19).</summary>
        public static PastedUrl Parse(string? url)
        {
            var text = url?.Trim() ?? "";
            if (!text.Contains("://", StringComparison.Ordinal))
            {
                text = "https://" + text;
            }

            if (text.Length == "https://".Length
                || !Uri.TryCreate(text, UriKind.Absolute, out var uri)
                || (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp)
                || uri.UserInfo.Length > 0
                || !uri.IsDefaultPort)
            {
                throw NotYouTube();
            }

            if (LaterHosts.Contains(uri.Host))
            {
                throw NotYet();
            }

            if (!YouTubeHosts.Contains(uri.Host))
            {
                throw NotYouTube();
            }

            var query = QueryHelpers.ParseQuery(uri.Query);
            var segments = uri.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);

            return segments switch
            {
                ["results"] => ParseSearch(Value(query, "search_query"), Value(query, "sp")),
                ["playlist"] => ParsePlaylist(Value(query, "list")),
                ["channel", var id] => ParseChannel(id, null),
                ["channel", var id, var tab] when tab is "videos" or "featured" => ParseChannel(id, null),
                ["channel", var id, "search"] => ParseChannel(id, Value(query, "query")),
                ["channel"] => throw new ArgumentException("A channel link needs a channel id."),
                _ => throw NotYet(),
            };
        }

        /// <summary>The <c>yt-dlp</c> command that lists the videos this link points to.</summary>
        internal string Build(int count, string commonArgs) => Kind switch
        {
            Playlist => PlaylistCommand.Build(Id!, count, commonArgs),
            Channel => ChannelCommand.Build(Id!, count, commonArgs, Phrase),
            _ => Sp is null
                ? SearchCommand.Build(Query!, count, commonArgs)
                : SearchCommand.BuildPasted(Query!, Sp, commonArgs),
        };

        private static PastedUrl ParseSearch(string? query, string? sp)
        {
            if (string.IsNullOrWhiteSpace(query))
            {
                throw new ArgumentException("A search link needs a search phrase (search_query).");
            }

            return new(Search, Query: query.Trim(), Sp: sp is null ? null : CheckSp(sp));
        }

        /// <summary>Removes YouTube's double URL encoding; accepts base64 characters only (R19).</summary>
        private static string CheckSp(string sp)
        {
            for (var i = 0; i < 3 && sp.Contains('%'); i++)
            {
                sp = Uri.UnescapeDataString(sp);
            }

            if (sp.Length > MaxSpLength || !SpValue().IsMatch(sp))
            {
                throw new ArgumentException("The search link's filters (sp) are not YouTube's.");
            }

            return sp;
        }

        private static PastedUrl ParsePlaylist(string? id)
        {
            if (id?.StartsWith("RD", StringComparison.Ordinal) == true)
            {
                throw NotYet();
            }

            PlaylistCommand.CheckId(id);
            return new(Playlist, Id: id);
        }

        private static PastedUrl ParseChannel(string id, string? phrase)
        {
            ChannelCommand.CheckId(id);
            return new(Channel, Id: id, Phrase: string.IsNullOrWhiteSpace(phrase) ? null : phrase.Trim());
        }

        /// <summary>The first value of a query parameter, or null when it is missing.</summary>
        private static string? Value(Dictionary<string, Microsoft.Extensions.Primitives.StringValues> query, string name) =>
            query.TryGetValue(name, out var values) ? values[0] : null;

        private static ArgumentException NotYouTube() =>
            new("This is not a YouTube link (https://www.youtube.com/...).");

        private static ArgumentException NotYet() =>
            new("This kind of YouTube link is not supported yet: paste a search, playlist or /channel/UC... link.");

        [GeneratedRegex(@"^[A-Za-z0-9+/_-]+=*\z", RegexOptions.CultureInvariant)]
        private static partial Regex SpValue();
    }
}
