using System.Globalization;
using System.Text.Json;

namespace ReelNest.Api.Discovery.Contracts
{
    /// <summary>How fields of a <c>yt-dlp</c> format read: shared by the offered manifest and the download's folder names.</summary>
    public static class ManifestFormat
    {
        public static bool IsNone(string? codec)
        {
            return string.IsNullOrWhiteSpace(codec) || string.Equals(codec, "none", StringComparison.OrdinalIgnoreCase);
        }

        public static string FormatBitrate(float? primary, object? fallback) =>
            BitrateKbps(primary, fallback) is { } kbps ? $"{kbps:0.#} kbps" : string.Empty;

        /// <summary>kbit/s: <paramref name="primary"/> (<c>vbr</c>, <c>abr</c>) when above 0, otherwise <paramref name="fallback"/> (<c>tbr</c>); null when neither is known.</summary>
        public static double? BitrateKbps(float? primary, object? fallback)
        {
            if (primary.HasValue && primary.Value > 0)
            {
                // A float read from JSON: rounded back to the digits yt-dlp wrote.
                return Math.Round((double)primary.Value, 3);
            }

            if (fallback is JsonElement jsonElement && jsonElement.ValueKind == JsonValueKind.Number && jsonElement.TryGetDouble(out var doubleValue))
            {
                return doubleValue;
            }

            if (fallback is double fallbackDouble && fallbackDouble > 0)
            {
                return fallbackDouble;
            }

            if (fallback is float fallbackFloat && fallbackFloat > 0)
            {
                return Math.Round((double)fallbackFloat, 3);
            }

            if (fallback is string fallbackString && double.TryParse(fallbackString, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed))
            {
                return parsed;
            }

            return null;
        }

        public static string BuildResolution(int? width, int? height)
        {
            if (width.HasValue && height.HasValue)
            {
                return $"{width}x{height}";
            }

            return string.Empty;
        }
    }
}
