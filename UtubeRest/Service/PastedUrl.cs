using System.Text.RegularExpressions;
using Microsoft.AspNetCore.WebUtilities;

namespace UtubeRest.Service
{
    /// <summary>
    /// A pasted link, taken apart into a search phrase (with YouTube's <c>sp</c>), a playlist id,
    /// a channel id (with a channel search phrase), or a video id, which lists nothing. <c>yt-dlp</c> only ever gets a URL rebuilt from these parts (R19).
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
                ["channel", var id] => ParseChannel(id, null),
                ["channel", var id, var tab] when tab is "videos" or "featured" => ParseChannel(id, null),
                ["channel", var id, "search"] => ParseChannel(id, Value(query, "query")),
                ["channel"] => throw new ArgumentException("A channel link needs a channel id."),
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
        /// Collects the videos of this link's listing, at most <paramref name="count"/>. With a length filter,
        /// videos without a duration are not listed (R10).
        /// </summary>
        internal SearchResults Results(int count) => new(limit: SearchCommand.Cap(count), needsDuration: HasLength);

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

            if (sp is null)
            {
                return new(Search, Query: query.Trim());
            }

            sp = CheckSp(sp);
            var (type, hasLength) = ReadFilters(sp);

            // Playlist and channel hits are all dropped, so such a listing would page on without ever filling.
            if (type is ChannelType or PlaylistType)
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
            return new(Channel, Id: id, Phrase: string.IsNullOrWhiteSpace(phrase) ? null : phrase.Trim());
        }

        /// <summary>The first value of a query parameter, or null when it is missing.</summary>
        private static string? Value(Dictionary<string, Microsoft.Extensions.Primitives.StringValues> query, string name) =>
            query.TryGetValue(name, out var values) ? values[0] : null;

        private static ArgumentException BadSp() =>
            new("The search link's filters (sp) are not YouTube's.");

        private static ArgumentException NotYouTube() =>
            new("This is not a YouTube link (https://www.youtube.com/...).");

        private static ArgumentException NotYet() =>
            new("This kind of YouTube link is not supported yet: paste a video, search, playlist or /channel/UC... link.");

        [GeneratedRegex(@"^[A-Za-z][A-Za-z0-9+.-]*://", RegexOptions.CultureInvariant)]
        private static partial Regex Scheme();

        [GeneratedRegex(@"^[A-Za-z0-9+/_-]+=*\z", RegexOptions.CultureInvariant)]
        private static partial Regex SpValue();
    }
}
