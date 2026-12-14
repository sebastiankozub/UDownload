using System.Text;

namespace ReelNest.Api.YtDlp;

/// <summary>
/// The <c>yt-dlp</c> arguments every module builds its commands from, taken from the <c>YtDlp</c> settings,
/// and the shell quoting of anything built from user input (commands run through a shell).
/// </summary>
public static class YtDlpArgs
{
    /// <summary>One shell word, whatever the value holds.</summary>
    public static string ShellQuote(string value) => $"'{value.Replace("'", "'\"'\"'")}'";

    /// <summary>For a download: cookies, user agent, rate limit, pauses, extractor arguments and retries.</summary>
    public static string Download(YtDlpOptions options)
    {
        var sb = new StringBuilder();

        if (HasCookies(options))
            sb.Append($" --cookies \"{options.CookiesFilePath}\"");

        if (!string.IsNullOrWhiteSpace(options.UserAgent))
            sb.Append($" --user-agent \"{options.UserAgent}\"");

        if (!string.IsNullOrWhiteSpace(options.RateLimit))
            sb.Append($" --rate-limit {options.RateLimit}");

        if (options.SleepRequestsSeconds > 0)
            sb.Append($" --sleep-requests {options.SleepRequestsSeconds}");

        if (!string.IsNullOrWhiteSpace(options.ExtractorArgs))
            sb.Append($" --extractor-args {ShellQuote(options.ExtractorArgs)}");

        if (options.Retries > 0)
            sb.Append($" --retries {options.Retries}");

        if (options.FragmentRetries > 0)
            sb.Append($" --fragment-retries {options.FragmentRetries}");

        return sb.ToString();
    }

    /// <summary>For a flat listing (searches, playlists, channels): the cookies only.</summary>
    public static string Listing(YtDlpOptions options) =>
        HasCookies(options) ? $" --cookies {ShellQuote(options.CookiesFilePath)}" : string.Empty;

    /// <summary>For reading one video's manifest: cookies, user agent and extractor arguments.</summary>
    public static string Manifest(YtDlpOptions options)
    {
        var sb = new StringBuilder(Listing(options));

        if (!string.IsNullOrWhiteSpace(options.UserAgent))
            sb.Append($" --user-agent {ShellQuote(options.UserAgent)}");

        if (!string.IsNullOrWhiteSpace(options.ExtractorArgs))
            sb.Append($" --extractor-args {ShellQuote(options.ExtractorArgs)}");

        return sb.ToString();
    }

    /// <summary>The last lines of a command's stderr, for a log or an error message.</summary>
    public static string LastLines(string text, int count) =>
        string.Join('\n', text.Split('\n', StringSplitOptions.RemoveEmptyEntries).TakeLast(count));

    private static bool HasCookies(YtDlpOptions options) =>
        options.UseCookies && !string.IsNullOrEmpty(options.CookiesFilePath) && File.Exists(options.CookiesFilePath);
}
