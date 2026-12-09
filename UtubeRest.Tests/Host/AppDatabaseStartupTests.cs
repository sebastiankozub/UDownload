using Microsoft.AspNetCore.Hosting;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using UtubeRest.Profiles;

namespace UtubeRest.Tests.Host;

/// <summary>The app database is created and brought up to date on start (INFRA-3, R43).</summary>
public sealed class AppDatabaseStartupTests
{
    [Fact]
    public void EmptyFolder_CreatesTheDatabase()
    {
        using var app = new TestApp();
        Directory.CreateDirectory(app.DataFolder);

        using var client = app.CreateClient();

        Assert.True(File.Exists(DatabaseFile(app.DataFolder)));
        using var scope = app.Services.CreateScope();
        var profiles = scope.ServiceProvider.GetRequiredService<ProfilesDbContext>().Database;
        Assert.NotEmpty(profiles.GetAppliedMigrations());
        Assert.Empty(profiles.GetPendingMigrations());
    }

    [Fact]
    public void MissingFolder_IsCreated()
    {
        using var app = new TestApp();
        Assert.False(Directory.Exists(app.DataFolder));

        using var client = app.CreateClient();

        Assert.True(File.Exists(DatabaseFile(app.DataFolder)));
    }

    [Fact]
    public void SecondStart_KeepsTheData()
    {
        var folder = Path.Combine(Path.GetTempPath(), "udownload-tests", Guid.NewGuid().ToString("N"));
        try
        {
            StartAndStop(folder);
            Execute(folder, "CREATE TABLE test_marker (x INTEGER); INSERT INTO test_marker VALUES (42);");

            using var app = new TestApp(builder => builder.UseSetting("Storage:DataPath", folder));
            using var client = app.CreateClient();

            Assert.Equal(42L, Scalar(folder, "SELECT x FROM test_marker"));
            using var scope = app.Services.CreateScope();
            var migrations = scope.ServiceProvider.GetRequiredService<ProfilesDbContext>().Database.GetMigrations().Count();
            Assert.Equal((long)migrations, Scalar(folder, "SELECT COUNT(*) FROM profiles_migrations"));
            Assert.Equal((long)migrations, Scalar(folder, "SELECT COUNT(DISTINCT MigrationId) FROM profiles_migrations"));
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            if (Directory.Exists(folder))
                Directory.Delete(folder, recursive: true);
        }
    }

    [Fact]
    public void UnusableFolder_StopsTheApi()
    {
        using var app = new TestApp();
        Directory.CreateDirectory(Path.GetDirectoryName(app.DataFolder)!);
        File.WriteAllText(app.DataFolder, "a file where the data folder should be");
        try
        {
            var error = Assert.Throws<InvalidOperationException>(() => app.CreateClient());

            Assert.StartsWith($"Cannot open the app database {app.DataFolder}/udownload.db", error.Message);
        }
        finally
        {
            File.Delete(app.DataFolder);
        }
    }

    private static string DatabaseFile(string folder) => Path.Combine(folder, "udownload.db");

    private static void StartAndStop(string folder)
    {
        using var app = new TestApp(builder => builder.UseSetting("Storage:DataPath", folder));
        using var client = app.CreateClient();
    }

    private static void Execute(string folder, string sql)
    {
        using var connection = new SqliteConnection($"Data Source={DatabaseFile(folder)}");
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }

    private static object? Scalar(string folder, string sql)
    {
        using var connection = new SqliteConnection($"Data Source={DatabaseFile(folder)}");
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        return command.ExecuteScalar();
    }
}
