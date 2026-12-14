using Microsoft.Extensions.Configuration;
using ReelNest.Api.Host;

namespace ReelNest.Api.Tests.Host;

public sealed class AppSettingsTests : IDisposable
{
    private const string Key = "YtDlp:RateLimit";
    private const string EnvironmentKey = "YtDlp__RateLimit";

    private readonly string _folder = Path.Combine(Path.GetTempPath(), "udl-settings-" + Guid.NewGuid().ToString("N"));

    public AppSettingsTests() => Directory.CreateDirectory(_folder);

    public void Dispose()
    {
        Environment.SetEnvironmentVariable(EnvironmentKey, null);
        Directory.Delete(_folder, recursive: true);
    }

    [Fact]
    public void EnvironmentBeatsConfigFolderBeatsShipped()
    {
        Assert.Equal("2M", Read());

        File.WriteAllText(Path.Combine(_folder, "appsettings.json"), "{ \"YtDlp\": { \"RateLimit\": \"1M\" } }");
        Assert.Equal("1M", Read());

        Environment.SetEnvironmentVariable(EnvironmentKey, "5M");
        Assert.Equal("5M", Read());
    }

    [Fact]
    public void RejectsABrokenConfigFileByName()
    {
        var file = Path.Combine(_folder, "appsettings.json");
        File.WriteAllText(file, "{ \"YtDlp\": { \"RateLimit\": ");

        var error = Assert.Throws<InvalidDataException>(() => Read());

        Assert.Contains(file, error.Message);
    }

    private string? Read()
    {
        var builder = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { [Key] = "2M" })
            .AddEnvironmentVariables();

        AppSettings.AddConfigFolder(builder, _folder);

        return builder.Build()[Key];
    }
}
