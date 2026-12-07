namespace UtubeRest.Tests;

/// <summary>Saved yt-dlp output from <c>Fixtures/</c>, copied next to the test assembly.</summary>
internal static class Fixture
{
    public static string[] ReadLines(string name) =>
        File.ReadAllLines(Path.Combine(AppContext.BaseDirectory, "Fixtures", name));
}
