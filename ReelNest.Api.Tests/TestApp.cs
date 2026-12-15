using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using ReelNest.Api.Host;

namespace ReelNest.Api.Tests;

/// <summary>
/// The whole API for an endpoint test, on a data folder of its own in the temp folder,
/// removed on dispose, so no test writes to <c>/home/app/data</c> (on Windows the current drive's).
/// Given a <see cref="TestDataFolder"/>, it runs on that one and leaves it, so a test can start the API there again.
/// </summary>
public sealed class TestApp(Action<IWebHostBuilder>? configure = null, TestDataFolder? dataFolder = null) : WebApplicationFactory<Program>
{
    public const string OwnerEmail = "owner@example.com";
    public const string OwnerPassword = "owner-password";

    private readonly TestDataFolder? _ownFolder = dataFolder is null ? new TestDataFolder() : null;

    public string DataFolder => (dataFolder ?? _ownFolder!).Path;

    /// <summary>The API in <c>local</c> mode with the owner's e-mail and password from the settings.</summary>
    public static TestApp Local(TestDataFolder? dataFolder = null, string email = OwnerEmail, string password = OwnerPassword,
        Action<IWebHostBuilder>? configure = null) =>
        new(builder =>
        {
            builder.UseSetting("Auth:Mode", "local");
            builder.UseSetting("Auth:AdminEmail", email);
            builder.UseSetting("Auth:AdminPassword", password);
            configure?.Invoke(builder);
        }, dataFolder);

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("Storage:DataPath", DataFolder);
        // No pooled connection may outlive a test: a pool cleared by another test at the wrong moment keeps it open (StorageOptions).
        builder.UseSetting("Storage:PoolConnections", "false");
        configure?.Invoke(builder);
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        _ownFolder?.Dispose();
    }
}

/// <summary>A data folder in the temp folder, removed on dispose; shared by APIs started one after another.</summary>
public sealed class TestDataFolder : IDisposable
{
    public string Path { get; } = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "reelnest-tests", Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(Path))
            Directory.Delete(Path, recursive: true);
    }
}
