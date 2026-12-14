using ReelNest.Api.Acquisition.Contracts;

namespace ReelNest.Api.Tests.Acquisition;

public class InfoFilesTests
{
    [Fact]
    public void Description_HasTitleAndText()
    {
        Assert.Equal("# Song\n\nFirst line\nSecond line", InfoFiles.Description("Song", "First line\nSecond line"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void Description_Missing_IsTitleOnly(string? description)
    {
        Assert.Equal("# Song", InfoFiles.Description("Song", description));
    }

    [Fact]
    public async Task Write_SavesBothFiles()
    {
        var folder = Directory.CreateTempSubdirectory().FullName;
        const string rawManifest = """{"id":"x","not_modelled":{"a":1},"title":"Zażółć"}""";

        await InfoFiles.WriteAsync(folder, "Song", "Text", rawManifest);

        Assert.Equal("# Song\n\nText", File.ReadAllText(Path.Combine(folder, "description.md")));
        Assert.Equal(rawManifest, File.ReadAllText(Path.Combine(folder, "manifest.json")));
        Directory.Delete(folder, recursive: true);
    }

    [Fact]
    public async Task Write_ReplacesOldFiles()
    {
        var folder = Directory.CreateTempSubdirectory().FullName;
        await InfoFiles.WriteAsync(folder, "Old title", "A much longer old description", """{"old":"manifest, longer"}""");

        await InfoFiles.WriteAsync(folder, "New", null, "{}");

        Assert.Equal("# New", File.ReadAllText(Path.Combine(folder, "description.md")));
        Assert.Equal("{}", File.ReadAllText(Path.Combine(folder, "manifest.json")));
        Directory.Delete(folder, recursive: true);
    }
}
