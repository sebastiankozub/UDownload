namespace ReelNest.Api.Discovery
{
    /// <summary>The source filter and source order of one search, applied by YouTube.</summary>
    public sealed class SourceFilter
    {
        // YouTube's codes. sp is a base64 protobuf message: field 1 is the order, field 2 holds the filters.
        private static readonly Dictionary<string, byte> UploadPeriods = new()
        {
            ["hour"] = 1, ["today"] = 2, ["week"] = 3, ["month"] = 4, ["year"] = 5,
        };

        private static readonly Dictionary<string, byte> Lengths = new()
        {
            ["short"] = 1, ["long"] = 2, ["medium"] = 3,
        };

        private static readonly Dictionary<string, byte> Features = new()
        {
            ["hd"] = 0x20, ["subtitles"] = 0x28, ["live"] = 0x40, ["4k"] = 0x70,
        };

        private string? _sp;
        private bool _isLive;

        /// <summary>YouTube mixes live streams into a length filter; they have no duration.</summary>
        public bool HasLength { get; private init; }

        public static SourceFilter Create(string? uploaded = null, string? length = null, string? features = null, string? order = null)
        {
            var period = Normalize(uploaded);
            var size = Normalize(length);
            var sortBy = Normalize(order);
            var featureCodes = (features ?? "")
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(feature => Code(Features, feature.ToLowerInvariant(), "feature"))
                .Distinct()
                .Order()
                .ToList();
            if (sortBy is not (null or "relevance" or "views"))
            {
                throw new ArgumentException($"Unknown order: {sortBy}.");
            }

            var byViews = sortBy == "views";

            // A live stream has no length yet.
            if (size is not null && featureCodes.Contains(Features["live"]))
            {
                throw new ArgumentException("Live cannot be combined with a length.");
            }

            if (period is null && size is null && featureCodes.Count == 0 && !byViews)
            {
                return new();
            }

            List<byte> filters = [];
            if (period is not null)
            {
                filters.AddRange([0x08, Code(UploadPeriods, period, "upload period")]);
            }

            // Videos only: without it a filtered search can end after a few hits.
            filters.AddRange([0x10, 1]);

            if (size is not null)
            {
                filters.AddRange([0x18, Code(Lengths, size, "length")]);
            }

            foreach (var feature in featureCodes)
            {
                filters.AddRange([feature, 1]);
            }

            byte[] message = [.. byViews ? new byte[] { 0x08, 3 } : [], 0x12, (byte)filters.Count, .. filters];

            return new() { _sp = Uri.EscapeDataString(Convert.ToBase64String(message)), HasLength = size is not null, _isLive = featureCodes.Contains(Features["live"]) };
        }

        /// <summary>YouTube's <c>sp</c> value, or null when nothing is asked of YouTube.</summary>
        public string? Sp => _sp;

        /// <summary>A local duration filter would drop every live stream.</summary>
        public void CheckAgainst(SearchFilter filter)
        {
            if (_isLive && filter.HasDuration)
            {
                throw new ArgumentException("Live cannot be combined with a duration.");
            }
        }

        private static byte Code(Dictionary<string, byte> codes, string value, string name) =>
            codes.TryGetValue(value, out var code) ? code : throw new ArgumentException($"Unknown {name}: {value}.");

        private static string? Normalize(string? value) =>
            string.IsNullOrWhiteSpace(value) ? null : value.Trim().ToLowerInvariant();
    }
}
