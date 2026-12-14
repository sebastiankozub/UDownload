using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using ReelNest.Api.Host;

namespace ReelNest.Api.Tests;

/// <summary>Tests that start the whole API never touch the real data folder (INFRA-3).</summary>
public sealed class TestAppTests
{
    [Fact]
    public void UsesATemporaryDataFolder()
    {
        string folder;
        using (var app = new TestApp())
        {
            folder = app.Services.GetRequiredService<IOptions<StorageOptions>>().Value.DataRoot;
            Assert.StartsWith(Path.GetTempPath(), folder);

            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, "left-behind.txt"), "x");
        }

        Assert.False(Directory.Exists(folder));
    }

    [Fact]
    public void EachAppHasItsOwnFolder()
    {
        using var first = new TestApp();
        using var second = new TestApp();

        Assert.NotEqual(DataRoot(first), DataRoot(second));
    }

    private static string DataRoot(TestApp app) =>
        app.Services.GetRequiredService<IOptions<StorageOptions>>().Value.DataRoot;
}
