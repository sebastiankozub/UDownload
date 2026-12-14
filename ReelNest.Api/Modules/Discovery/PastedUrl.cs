using System.Text.RegularExpressions;
using Microsoft.AspNetCore.WebUtilities;
using ReelNest.Api.Discovery.Contracts;

namespace ReelNest.Api.Discovery
{
    /// <summary>
    /// A pasted link, taken apart into a search phrase (with YouTube's <c>sp</c>), a playlist id,
    /// a channel (id, handle or name, with a tab or a channel search phrase), or a video id, which lists nothing. <c>yt-dlp</c> only ever gets a URL rebuilt from these parts (R19).
    /// </summary>
    public sealed partial record PastedUrl(string Kind, string? Query = null, string? Sp = null, string? Id = null, string? Phrase = null)
    {
        public const string Search = "search";
        public const string Playlist = "playlist";
        public const string Channel = "channel";
        public const string Video = "video";

        private const int MaxSpLength = 100;

        // YouTube's codes of the type filter.
        private const ulong ChannelType = 2;
        private const ulong PlaylistType = 3;
        private const ulong ShortsType = 9;

        /// <summary>The channel tab to list when it is not the videos tab: <c>shorts</c> or <c>streams</c>.</summary>
        public string? Tab { get; private init; }

        /// <summary>True when the search link's <c>sp</c> filters by length.</summary>
        internal bool HasLength { get; private init; }

        private static readonly HashSet<string> YouTubeHosts = new(StringComparer.OrdinalIgnoreCase)
        {
            "youtube.com", "www.youtube.com", "m.youtube.com",
        };

        /// <summary>YouTube hosts whose links come in later slices (paste-mix-music).</summary>
        private static readonly HashSet<string> LaterHosts = new(StringComparer.OrdinalIgnoreCase)
        {
            "music.youtube.com",
        };

        /// <summary>Throws <see cref="ArgumentException"/> for anything that is not a supported YouTube link (R19).</summary>
        public static PastedUrl Parse(string? url)
        {
            if (ReadWebAddress(url) is not { } uri)
            {
                throw NotYouTube();
            }

            if (LaterHosts.Contains(uri.Host))
            {
                throw NotYet();
            }

            var segments = uri.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);
            if (uri.Host.Equals("youtu.be", StringComparison.OrdinalIgnoreCase))
            {
                return ParseVideo(url);
            }

            if (!IsYouTubeHost(uri.Host))
            {
                throw NotYouTube();
            }

            var query = QueryHelpers.ParseQuery(uri.Query);

            return segments switch
            {
                ["watch"] or ["shorts" or "live", _] => ParseVideo(url),
                ["results"] => ParseSearch(Value(query, "search_query"), Value(query, "sp")),
                ["playlist"] => ParsePlaylist(Value(query, "list")),
                ["channel", var id, "search"] => ParseChannel(id, Value(query, "query")),
                ["channel", var id, .. var rest] => ParseChannel(id, null) with { Tab = ReadTab(rest) },
                ["channel"] => throw new ArgumentException("A channel link needs a channel id."),
                ["c" or "user"] => throw BadName(),
                [['@', ..] handle, "search"] => Named(handle) with { Phrase = Trimmed(Value(query, "query")) },
                ["c" or "user", var name, "search"] =>
                    Named($"{segments[0]}/{name}") with { Phrase = Trimmed(Value(query, "query")) },
                [['@', ..] handle, .. var rest] => Named(handle) with { Tab = ReadTab(rest) },
                ["c" or "user", var name, .. var rest] => Named($"{segments[0]}/{name}") with { Tab = ReadTab(rest) },
                _ => throw NotYet(),
            };
        }

        /// <summary>
        /// A typed or pasted web address (<c>https</c>, <c>http</c> or no scheme; no user info, no port),
        /// or null when it is not one.
        /// </summary>
        internal static Uri? ReadWebAddress(string? url)
        {
            var text = url?.Trim() ?? "";
            if (!Scheme().IsMatch(text))
            {
                text = "https://" + text;
            }

            return text.Length > "https://".Length
                && Uri.TryCreate(text, UriKind.Absolute, out var uri)
                && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp)
                && uri.UserInfo.Length == 0
                && uri.IsDefaultPort
                    ? uri
                    : null;
        }

        internal static bool IsYouTubeHost(string host) => YouTubeHosts.Contains(host);

        /// <summary>
        /// Collects the videos of this link's listing. A search with <c>sp</c> and a channel search are stopped once
        /// <paramref name="count"/> are listed; the other commands end by themselves, and stopping one then can damage
        /// the cookie file it is saving. With a length filter, videos without a duration are not listed (R10).
        /// </summary>
        internal SearchResults Results(int count) =>
            new(limit: Sp is not null || Phrase is not null ? SearchCommand.Cap(count) : null, needsDuration: HasLength);

        /// <summary>The <c>yt-dlp</c> command that lists the videos this link points to.</summary>
        internal string Build(int count, string commonArgs) => Kind switch
        {
            Playlist => PlaylistCommand.Build(Id!, count, commonArgs),
            Channel => ChannelCommand.BuildTab(Id!, Tab, count, commonArgs, Phrase),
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

            if (sp is null)
            {
                return new(Search, Query: query.Trim());
            }

            sp = CheckSp(sp);
            var (type, hasLength) = ReadFilters(sp);

            // Playlist and channel hits are all dropped, and yt-dlp reads no Shorts hits: such a listing stays empty.
            if (type is ChannelType or PlaylistType or ShortsType)
            {
                throw NotYet();
            }

            return new(Search, Query: query.Trim(), Sp: sp) { HasLength = hasLength };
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
                throw BadSp();
            }

            return sp;
        }

        /// <summary>
        /// The result type and whether there is a length filter. <c>sp</c> is a base64 protobuf message
        /// (see <see cref="SourceFilter"/>): field 2 holds the filters, in which 2 is the type and 3 the length.
        /// </summary>
        private static (ulong? Type, bool HasLength) ReadFilters(string sp)
        {
            var base64 = sp.TrimEnd('=').Replace('-', '+').Replace('_', '/');
            byte[] message;
            try
            {
                message = Convert.FromBase64String(base64.PadRight((base64.Length + 3) / 4 * 4, '='));
            }
            catch (FormatException)
            {
                throw BadSp();
            }

            ulong? type = null;
            var hasLength = false;
            foreach (var field in Fields(message))
            {
                if (field.Number != 2)
                {
                    continue;
                }

                foreach (var filter in Fields(field.Bytes))
                {
                    if (filter.Number == 2)
                    {
                        type = filter.Value;
                    }

                    hasLength |= filter.Number == 3;
                }
            }

            return (type, hasLength);
        }

        /// <summary>The fields of a protobuf message: numbers (wire type 0) and byte blocks (wire type 2).</summary>
        private static List<(ulong Number, ulong Value, byte[] Bytes)> Fields(byte[] message)
        {
            var fields = new List<(ulong, ulong, byte[])>();
            var position = 0;

            ulong ReadVarint()
            {
                ulong value = 0;
                for (var shift = 0; shift < 64 && position < message.Length; shift += 7)
                {
                    var next = message[position++];
                    value |= (ulong)(next & 0x7F) << shift;
                    if (next < 0x80)
                    {
                        return value;
                    }
                }

                throw BadSp();
            }

            while (position < message.Length)
            {
                var tag = ReadVarint();
                switch (tag & 7)
                {
                    case 0:
                        fields.Add((tag >> 3, ReadVarint(), []));
                        break;
                    case 2:
                        var length = ReadVarint();
                        if (length > (ulong)(message.Length - position))
                        {
                            throw BadSp();
                        }

                        fields.Add((tag >> 3, 0, message[position..(position + (int)length)]));
                        position += (int)length;
                        break;
                    default:
                        throw BadSp();
                }
            }

            return fields;
        }

        private static PastedUrl ParseVideo(string? url)
        {
            try
            {
                return new(Video, Id: VideoLink.ParseId(url));
            }
            catch (ArgumentException)
            {
                throw new ArgumentException("A video link needs a video id (11 characters).");
            }
        }

        private static PastedUrl ParsePlaylist(string? id)
        {
            if (id?.StartsWith("RD", StringComparison.Ordinal) == true)
            {
                throw NotYet();
            }

            if (string.IsNullOrEmpty(id))
            {
                throw new ArgumentException("A playlist link needs a playlist id (list=).");
            }

            PlaylistCommand.CheckId(id);
            return new(Playlist, Id: id);
        }

        private static PastedUrl ParseChannel(string id, string? phrase)
        {
            ChannelCommand.CheckId(id);
            return new(Channel, Id: id, Phrase: Trimmed(phrase));
        }

        private static string? Trimmed(string? phrase) => string.IsNullOrWhiteSpace(phrase) ? null : phrase.Trim();

        /// <summary>A channel known by <c>@handle</c>, <c>c/name</c> or <c>user/name</c>, decoded and checked (R19).</summary>
        private static PastedUrl Named(string path)
        {
            var id = Uri.UnescapeDataString(path);
            var name = id.StartsWith('@') ? id[1..] : id[(id.IndexOf('/') + 1)..];

            return ChannelName().IsMatch(name) ? new(Channel, Id: id) : throw BadName();
        }

        /// <summary>Null for the videos tab, which a bare or <c>featured</c> link means too.</summary>
        private static string? ReadTab(string[] rest) => rest switch
        {
            [] or ["videos" or "featured"] => null,
            ["shorts" or "streams"] => rest[0],
            _ => throw NotYet(),
        };

        /// <summary>The first value of a query parameter, or null when it is missing.</summary>
        private static string? Value(Dictionary<string, Microsoft.Extensions.Primitives.StringValues> query, string name) =>
            query.TryGetValue(name, out var values) ? values[0] : null;

        private static ArgumentException BadSp() =>
            new("The search link's filters (sp) are not YouTube's.");

        private static ArgumentException BadName() =>
            new("A channel link needs a channel name of letters, digits, _, - or . (at most 100).");

        private static ArgumentException NotYouTube() =>
            new("This is not a YouTube link (https://www.youtube.com/...).");

        private static ArgumentException NotYet() =>
            new("This kind of YouTube link is not supported yet: paste a video, search, playlist or channel link.");

        [GeneratedRegex(@"^[A-Za-z][A-Za-z0-9+.-]*://", RegexOptions.CultureInvariant)]
        private static partial Regex Scheme();

        [GeneratedRegex(@"^[A-Za-z0-9+/_-]+=*\z", RegexOptions.CultureInvariant)]
        private static partial Regex SpValue();

        // Handles may be in any script; at least one letter or digit, so a name is never "." or "..".
        [GeneratedRegex(@"^(?=.*[\p{L}\p{Nd}])[\p{L}\p{M}\p{Nd}_.\-·]{1,100}\z", RegexOptions.CultureInvariant)]
        private static partial Regex ChannelName();
    }
}
