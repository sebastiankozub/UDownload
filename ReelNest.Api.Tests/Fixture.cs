namespace ReelNest.Api.Tests;

/// <summary>Saved yt-dlp output and API snapshots from <c>Fixtures/</c>, copied next to the test assembly.</summary>
internal static class Fixture
{
    public static string[] ReadLines(string name) =>
        File.ReadAllLines(Path.Combine(AppContext.BaseDirectory, "Fixtures", name));

    public static string ReadAllText(string name) =>
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", name));
}
