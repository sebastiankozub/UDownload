using Microsoft.Extensions.Configuration.EnvironmentVariables;
using Microsoft.Extensions.Configuration.Json;

namespace UtubeRest
{
    /// <summary>Where the API takes its settings from (R24): environment, then the config folder, then the shipped files.</summary>
    public static class AppSettings
    {
        /// <summary>Adds the config folder's <c>appsettings.json</c> (optional) just before the environment variables, so <c>.env</c> still wins.</summary>
        public static void AddConfigFolder(IConfigurationBuilder builder, string configFolder)
        {
            var file = new JsonConfigurationSource
            {
                Path = Path.Combine(configFolder, Service.ConfigFolder.FileName),
                Optional = true,
                ReloadOnChange = false,
            };
            file.ResolveFileProvider();

            var environment = builder.Sources
                .Select((source, index) => (source, index))
                .LastOrDefault(pair => pair.source is EnvironmentVariablesConfigurationSource { Prefix: null or "" });

            if (environment.source is null)
            {
                builder.Add(file);
                builder.AddEnvironmentVariables();
            }
            else
            {
                builder.Sources.Insert(environment.index, file);
            }
        }
    }
}
