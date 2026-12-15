using System.Data.Common;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace ReelNest.Api.Host
{
    /// <summary>A module's part of the app database: its <c>DbContext</c> and the prefix of its tables (R42).</summary>
    public sealed record ModuleDatabase(Type Context, string Prefix)
    {
        /// <summary>The module's own migration history, so modules never share <c>__EFMigrationsHistory</c>.</summary>
        public string HistoryTable => Prefix + "migrations";
    }

    /// <summary>
    /// The app database: one SQLite file in the data folder, one <c>DbContext</c> per module on it (decision 006).
    /// </summary>
    public static class AppDatabase
    {
        public static IServiceCollection AddModuleDatabase<TContext>(this IServiceCollection services, string prefix)
            where TContext : DbContext
        {
            var module = new ModuleDatabase(typeof(TContext), prefix);
            services.AddSingleton(module);
            services.AddDbContext<TContext>((provider, options) =>
                options.UseModuleSqlite(ConnectionString(provider.GetRequiredService<IOptions<StorageOptions>>().Value), module));
            // Hosted services start in order, so register modules before anything that uses the database.
            services.TryAddEnumerable(ServiceDescriptor.Singleton<IHostedService, AppDatabaseStartup>());
            return services;
        }

        public static DbContextOptionsBuilder UseModuleSqlite(this DbContextOptionsBuilder options, string connectionString, ModuleDatabase module) =>
            options.UseSqlite(connectionString, sqlite => sqlite.MigrationsHistoryTable(module.HistoryTable));

        public static DbContextOptionsBuilder UseModuleSqlite(this DbContextOptionsBuilder options, DbConnection connection, ModuleDatabase module) =>
            options.UseSqlite(connection, sqlite => sqlite.MigrationsHistoryTable(module.HistoryTable));

        public static string ConnectionString(StorageOptions storage) =>
            new SqliteConnectionStringBuilder { DataSource = storage.DatabaseFile, Pooling = storage.PoolConnections }.ToString();

        /// <summary>
        /// Creates the data folder when missing and applies every module's migrations (R43):
        /// a database the API cannot open or bring up to date stops it with a message naming the file.
        /// </summary>
        public static void Migrate(IServiceProvider services)
        {
            var storage = services.GetRequiredService<IOptions<StorageOptions>>().Value;
            var file = storage.DatabaseFile;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(file)!);
                MoveOldDatabase(storage.OldDatabaseFile, file, services.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(AppDatabase)));
                using var scope = services.CreateScope();
                foreach (var module in scope.ServiceProvider.GetServices<ModuleDatabase>())
                    ((DbContext)scope.ServiceProvider.GetRequiredService(module.Context)).Database.Migrate();
            }
            catch (Exception error)
            {
                throw new InvalidOperationException($"Cannot open the app database {file}: {error.Message}", error);
            }
        }

        /// <summary>
        /// Gives the database of an install from before the rename its new name (R87, planned by <see cref="AppDatabaseMove"/>):
        /// the old database is opened once, so SQLite folds its WAL or journal back in and removes them, then renamed in one step.
        /// </summary>
        private static void MoveOldDatabase(string oldFile, string newFile, ILogger logger)
        {
            var plan = AppDatabaseMove.Plan(oldFile, newFile, File.Exists);
            if (plan.KeepBoth)
                logger.LogWarning("Both {OldFile} and {NewFile} exist: the new one is used, the old one is left as it is. Once the app shows your users and profiles, delete or move the old file to end this warning.", oldFile, newFile);
            if (!plan.Move)
                return;
            try
            {
                Settle(oldFile);
                var left = AppDatabaseMove.Sidecars.Select(suffix => oldFile + suffix).Where(File.Exists).ToList();
                if (left.Count > 0)
                    throw new IOException($"{string.Join(", ", left)} could not be folded into the database");
                foreach (var stale in plan.Delete)
                    File.Delete(stale);
                File.Move(oldFile, newFile);
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or SqliteException)
            {
                throw new IOException($"Cannot move {oldFile} to {newFile}: {error.Message}", error);
            }
            logger.LogInformation("Moved the app database {OldFile} to {NewFile}.", oldFile, newFile);
        }

        /// <summary>Opens the database alone and closes it: a hot journal is rolled back, the WAL written into the file and removed.</summary>
        private static void Settle(string file)
        {
            using var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = file, Pooling = false }.ToString());
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT count(*) FROM sqlite_master; PRAGMA wal_checkpoint(TRUNCATE);";
            command.ExecuteNonQuery();
        }
    }

    /// <summary>Brings the app database up to date before the API serves anything.</summary>
    internal sealed class AppDatabaseStartup(IServiceProvider services) : IHostedService
    {
        public Task StartAsync(CancellationToken cancellationToken)
        {
            AppDatabase.Migrate(services);
            return Task.CompletedTask;
        }

        public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
