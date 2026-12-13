using System.Globalization;
using System.Text.Json;

namespace UtubeRest.Discovery.Contracts
{
    /// <summary>How fields of a <c>yt-dlp</c> format read: shared by the offered manifest and the download's folder names.</summary>
    public static class ManifestFormat
    {
        public static bool IsNone(string? codec)
        {
            return string.IsNullOrWhiteSpace(codec) || string.Equals(codec, "none", StringComparison.OrdinalIgnoreCase);
        }

        public static string FormatBitrate(float? primary, object? fallback)
        {
            if (primary.HasValue && primary.Value > 0)
            {
                return $"{primary.Value:0.#} kbps";
            }

            if (fallback is JsonElement jsonElement && jsonElement.ValueKind == JsonValueKind.Number && jsonElement.TryGetDouble(out var doubleValue))
            {
                return $"{doubleValue:0.#} kbps";
            }

            if (fallback is double fallbackDouble && fallbackDouble > 0)
            {
                return $"{fallbackDouble:0.#} kbps";
            }

            if (fallback is float fallbackFloat && fallbackFloat > 0)
            {
                return $"{fallbackFloat:0.#} kbps";
            }

            if (fallback is string fallbackString && double.TryParse(fallbackString, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed))
            {
                return $"{parsed:0.#} kbps";
            }

            return string.Empty;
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
