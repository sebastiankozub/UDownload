using ReelNest.Api.Discovery;

namespace ReelNest.Api.Tests.Discovery;

public class ManifestCommandTests
{
    [Fact]
    public void Manifest_command_solves_the_js_challenge()
    {
        var command = ManifestCommand.Build("https://www.youtube.com/watch?v=abc&t=1", "");

        Assert.Contains("--js-runtime node", command);
        Assert.Contains("--no-playlist", command);
        Assert.Contains("--dump-json", command);
        Assert.EndsWith("'https://www.youtube.com/watch?v=abc&t=1'", command);
    }
}
