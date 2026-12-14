using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Drawing;
using ReelNest.Api.Discovery.Contracts;

namespace ReelNest.Api.Discovery
{
    public class AvManifest
    {
        //public required string Title { get; set; }

        //public VideoId Id { get; }
        public required string Id { get; set; }

        public string Url => $"https://www.youtube.com/watch?v={Id}";

        public required string Title { get; set; }

        public string? Channel { get; set; }

        public string? Uploader { get; set; }

        public string? Thumbnail { get; set; }

        public long? ViewCount { get; set; }

        public int? Duration { get; set; }

        //public Author Author { get; } = author;

        public DateTimeOffset UploadDate { get; set; }

        public required string Description { get; set; }

        //public TimeSpan? Duration { get; set; }

        //public IReadOnlyList<Thumbnail> Thumbnails { get; } = thumbnails;

        public required IReadOnlyList<string> Keywords { get; set; }

        public required IReadOnlyList<AudioAvStream> AudioStreams { get; set; }
        public required IReadOnlyList<VideoAvStream> VideoStreams { get; set; }

        //public Engagement Engagement { get; } = engagement;

        //[ExcludeFromCodeCoverage]
        //public override string ToString() => $"Video ({Title})";
    }

    public class VideoAvStream : AvStream
    {
        public required string VideoCodec { get; set; }

        public  required string VideoQuality { get; set; }

        public required string VideoResolution { get; set; }

        /// <summary>Pixels; null when <c>yt-dlp</c> gives none.</summary>
        public int? Height { get; set; }

        public override string ToString() => $"Video-only ({VideoQuality} | {Container})";
    }

    public class AudioAvStream : AvStream
    {

        public required string AudioCodec { get; set; }

        public required string? AudioLanguage { get; set; }

        public required string? IsAudioLanguageDefault { get; set; }

        public override string ToString() => AudioLanguage is not null
                ? $"Audio-only ({Container} | {AudioLanguage})"
                : $"Audio-only ({Container})";
    }

    public abstract class AvStream
    {
        public required string HashId { get; set; }

        public required string FormatId { get; set; }

        public string? FormatNote { get; set; }

        public required string Url { get; set; }

        public required string Container { get; set; }

        public required string Size { get; set; }

        public required string Bitrate { get; set; }

        /// <summary>The file extension (<c>mp4</c>, <c>webm</c>, <c>m4a</c>); <see cref="Container"/> may say <c>mp4_dash</c>.</summary>
        public string Ext { get; set; } = "";

        /// <summary>kbit/s as a number, for the preselection (R84); null when unknown.</summary>
        public double? BitrateKbps { get; set; }

        public bool IsAudioStream => this is AudioAvStream;
        public bool IsVideoStream => this is VideoAvStream;
    }
}
