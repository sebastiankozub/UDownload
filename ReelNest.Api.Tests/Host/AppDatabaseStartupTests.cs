using Microsoft.AspNetCore.Hosting;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ReelNest.Api.Profiles;

namespace ReelNest.Api.Tests.Host;

/// <summary>The app database is created and brought up to date on start (INFRA-3, R43), moved from its old name (R87).</summary>
public sealed class AppDatabaseStartupTests
{
    [Fact]
    public void EmptyFolder_CreatesTheDatabase()
    {
        using var app = new TestApp();
        Directory.CreateDirectory(app.DataFolder);

        using var client = app.CreateClient();

        Assert.True(File.Exists(DatabaseFile(app.DataFolder)));
        Assert.False(File.Exists(Path.Combine(app.DataFolder, "udownload.db")));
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
        var folder = Path.Combine(Path.GetTempPath(), "reelnest-tests", Guid.NewGuid().ToString("N"));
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

            Assert.StartsWith($"Cannot open the app database {app.DataFolder}/reelnest.db", error.Message);
        }
        finally
        {
            File.Delete(app.DataFolder);
        }
    }

    [Fact]
    public void OldDatabase_IsMovedWithItsData()
    {
        using var folder = new TestDataFolder();
        StartAndStop(folder.Path);
        Execute(folder.Path, "CREATE TABLE test_marker (x INTEGER); INSERT INTO test_marker VALUES (42);");
        SqliteConnection.ClearAllPools();
        File.Move(DatabaseFile(folder.Path), OldFile(folder.Path));
        File.WriteAllBytes(OldFile(folder.Path) + "-wal", []);
        File.WriteAllBytes(OldFile(folder.Path) + "-shm", []);

        StartAndStop(folder.Path);

        Assert.Equal(42L, Scalar(folder.Path, "SELECT x FROM test_marker"));
        Assert.Empty(Directory.GetFiles(folder.Path, "udownload.db*"));
    }

    [Fact]
    public void BothDatabases_UsesTheNewOne()
    {
        using var folder = new TestDataFolder();
        StartAndStop(folder.Path);
        Execute(folder.Path, "CREATE TABLE test_marker (x INTEGER); INSERT INTO test_marker VALUES (1);");
        SqliteConnection.ClearAllPools();
        File.Copy(DatabaseFile(folder.Path), OldFile(folder.Path));
        Execute(folder.Path, "UPDATE test_marker SET x = 2;");
        SqliteConnection.ClearAllPools();
        var old = File.ReadAllBytes(OldFile(folder.Path));
        var logs = new LogLines();

        using (var app = new TestApp(builder => builder.ConfigureLogging(logging => logging.AddProvider(logs)), folder))
        using (app.CreateClient()) { }

        Assert.Equal(2L, Scalar(folder.Path, "SELECT x FROM test_marker"));
        SqliteConnection.ClearAllPools();
        Assert.Equal(old, File.ReadAllBytes(OldFile(folder.Path)));
        Assert.Contains(logs.Warnings, line => line.Contains("udownload.db") && line.Contains("reelnest.db"));
    }

    [Fact]
    public void OldDatabase_WithAWalLeftByAKilledApi_KeepsItsRows()
    {
        using var folder = new TestDataFolder();
        StartAndStop(folder.Path);
        Execute(folder.Path, "CREATE TABLE test_marker (x INTEGER);");
        SqliteConnection.ClearAllPools();
        // A copy taken while a connection still holds the newest row in the WAL, as a killed API leaves it.
        var source = new TestDataFolder();
        try
        {
            Directory.CreateDirectory(source.Path);
            File.Copy(DatabaseFile(folder.Path), Path.Combine(source.Path, "udownload.db"));
            using var open = new SqliteConnection($"Data Source={Path.Combine(source.Path, "udownload.db")};Pooling=False");
            open.Open();
            using (var command = open.CreateCommand())
            {
                command.CommandText = "PRAGMA journal_mode=WAL; PRAGMA wal_autocheckpoint=0; INSERT INTO test_marker VALUES (42);";
                command.ExecuteNonQuery();
            }
            File.Delete(DatabaseFile(folder.Path));
            foreach (var suffix in new[] { "", "-wal", "-shm" })
                File.Copy(Path.Combine(source.Path, "udownload.db" + suffix), OldFile(folder.Path) + suffix);
        }
        finally
        {
            source.Dispose();
        }
        Assert.True(new FileInfo(OldFile(folder.Path) + "-wal").Length > 0);

        StartAndStop(folder.Path);

        Assert.Equal(42L, Scalar(folder.Path, "SELECT x FROM test_marker"));
        Assert.Empty(Directory.GetFiles(folder.Path, "udownload.db*"));
    }

    [Fact]
    public void StaleFilesOfTheNewName_AreDeleted()
    {
        using var folder = new TestDataFolder();
        StartAndStop(folder.Path);
        Execute(folder.Path, "CREATE TABLE test_marker (x INTEGER); INSERT INTO test_marker VALUES (42);");
        SqliteConnection.ClearAllPools();
        File.Move(DatabaseFile(folder.Path), OldFile(folder.Path));
        File.WriteAllBytes(OldFile(folder.Path) + "-wal", []);
        File.WriteAllText(DatabaseFile(folder.Path) + "-wal", "not a WAL of this database");

        StartAndStop(folder.Path);

        Assert.Equal(42L, Scalar(folder.Path, "SELECT x FROM test_marker"));
        Assert.Empty(Directory.GetFiles(folder.Path, "udownload.db*"));
    }

    [Fact]
    public void FailedMove_StopsTheApi()
    {
        using var folder = new TestDataFolder();
        StartAndStop(folder.Path);
        SqliteConnection.ClearAllPools();
        File.Move(DatabaseFile(folder.Path), OldFile(folder.Path));
        var old = File.ReadAllBytes(OldFile(folder.Path));
        // A folder where the new file should go: the move fails on every system.
        Directory.CreateDirectory(DatabaseFile(folder.Path));

        using (var app = new TestApp(dataFolder: folder))
        {
            var error = Assert.Throws<InvalidOperationException>(() => app.CreateClient());

            Assert.Contains("udownload.db", error.Message);
            Assert.Contains("reelnest.db", error.Message);
        }
        SqliteConnection.ClearAllPools();
        Assert.Equal(old, File.ReadAllBytes(OldFile(folder.Path)));
    }

    private static string OldFile(string folder) => Path.Combine(folder, "udownload.db");

    /// <summary>The warnings the API logs, for a test to read.</summary>
    private sealed class LogLines : ILoggerProvider
    {
        public List<string> Warnings { get; } = [];

        public ILogger CreateLogger(string categoryName) => new Lines(Warnings);

        public void Dispose() { }

        private sealed class Lines(List<string> warnings) : ILogger
        {
            public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

            public bool IsEnabled(LogLevel logLevel) => true;

            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
            {
                if (logLevel == LogLevel.Warning)
                    lock (warnings) warnings.Add(formatter(state, exception));
            }
        }
    }

    private static string DatabaseFile(string folder) => Path.Combine(folder, "reelnest.db");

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
