using Microsoft.Extensions.Configuration;
using ReelNest.Api.Host;

namespace ReelNest.Api.Tests.Host;

public sealed class ConfigFolderTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "udl-config-" + Guid.NewGuid().ToString("N"));

    public ConfigFolderTests() => Directory.CreateDirectory(_folder);

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public void WritesTheDefaultFile_WhenMissing()
    {
        ConfigFolder.EnsureDefaults(_folder);

        var file = Path.Combine(_folder, ConfigFolder.FileName);
        Assert.True(File.Exists(file));

        var text = File.ReadAllText(file);
        Assert.Contains("\"YtDlp\"", text);
        Assert.Contains("\"Cors\"", text);
        Assert.Contains("\"Storage\"", text);

        // Every setting is commented out, so the shipped values still apply (R24).
        var settings = new ConfigurationBuilder().AddJsonFile(file).Build();
        Assert.Empty(settings.AsEnumerable().Where(pair => pair.Value is not null));
    }

    [Fact]
    public void TemplateListsTheDownloadTimeLimit()
    {
        ConfigFolder.EnsureDefaults(_folder);

        var file = Path.Combine(_folder, ConfigFolder.FileName);
        var text = File.ReadAllText(file);

        // Listed in the YtDlp section, commented out like the search's limit (R24).
        Assert.Contains("//   \"SearchTimeoutSeconds\": 600,", text);
        Assert.Contains("//   \"DownloadTimeoutSeconds\": 7200", text);

        var settings = new ConfigurationBuilder().AddJsonFile(file).Build();
        Assert.Null(settings["YtDlp:DownloadTimeoutSeconds"]);
    }

    [Fact]
    public void NeverOverwritesAnExistingFile()
    {
        var file = Path.Combine(_folder, ConfigFolder.FileName);
        var edited = "{ \"YtDlp\": { \"RateLimit\": \"1M\" } }";
        File.WriteAllText(file, edited);

        ConfigFolder.EnsureDefaults(_folder);

        Assert.Equal(edited, File.ReadAllText(file));
    }
}
