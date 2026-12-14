using System.Text.RegularExpressions;
using ReelNest.Api.YtDlp;

namespace ReelNest.Api.Tests.Host;

/// <summary>R29: every setting a user can change in .env has an explained line in .env.example.</summary>
public sealed class EnvExampleTests
{
    // Set by Windows and by Visual Studio, not by the user.
    private static readonly string[] NotSettings = ["APPDATA", "DOCKER_REGISTRY"];

    [Fact]
    public void ListsEveryComposeVariable()
    {
        var used = new[] { "docker-compose.yml", "docker-compose.dev.yml" }
            .SelectMany(file => File.ReadLines(RepoFile(file)))
            .Where(line => !line.TrimStart().StartsWith('#'))
            // ${NAME...}, but not $$NAME, which is the container's own shell variable.
            .SelectMany(line => Regex.Matches(line, @"(?<!\$)\$\{([A-Za-z_][A-Za-z0-9_]*)"))
            .Select(match => match.Groups[1].Value)
            .Except(NotSettings)
            .ToList();

        Assert.NotEmpty(used);
        Assert.Empty(used.Except(Listed()));
    }

    [Fact]
    public void ListsEveryYtDlpOption()
    {
        var lines = File.ReadAllLines(RepoFile(".env.example"));
        var options = typeof(YtDlpOptions).GetProperties().Select(property => "YtDlp__" + property.Name).ToList();

        Assert.Empty(options.Except(Listed()));
        // Explained: a comment of its own right above, not another setting or a section heading.
        Assert.Empty(options.Where(option =>
        {
            var above = lines[Array.FindIndex(lines, line => NameOf(line) == option) - 1];
            return !above.StartsWith('#') || above.StartsWith("# ---") || NameOf(above) is not null;
        }));
    }

    private static IEnumerable<string> Listed() =>
        File.ReadLines(RepoFile(".env.example")).Select(NameOf).OfType<string>();

    /// <summary>The setting a line of .env.example holds, commented out or not.</summary>
    private static string? NameOf(string line)
    {
        var match = Regex.Match(line, @"^#?\s*([A-Za-z_][A-Za-z0-9_]*)=");
        return match.Success ? match.Groups[1].Value : null;
    }

    private static string RepoFile(string name)
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "docker-compose.yml")))
            folder = folder.Parent;

        Assert.NotNull(folder);
        return Path.Combine(folder.FullName, name);
    }
}
