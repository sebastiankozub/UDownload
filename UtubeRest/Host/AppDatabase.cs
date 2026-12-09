using System.Data.Common;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using UtubeRest.Options;

namespace UtubeRest.Host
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
            new SqliteConnectionStringBuilder { DataSource = storage.DatabaseFile }.ToString();

        /// <summary>
        /// Creates the data folder when missing and applies every module's migrations (R43):
        /// a database the API cannot open or bring up to date stops it with a message naming the file.
        /// </summary>
        public static void Migrate(IServiceProvider services)
        {
            var file = services.GetRequiredService<IOptions<StorageOptions>>().Value.DatabaseFile;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(file)!);
                using var scope = services.CreateScope();
                foreach (var module in scope.ServiceProvider.GetServices<ModuleDatabase>())
                    ((DbContext)scope.ServiceProvider.GetRequiredService(module.Context)).Database.Migrate();
            }
            catch (Exception error)
            {
                throw new InvalidOperationException($"Cannot open the app database {file}: {error.Message}", error);
            }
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
