using ReelNest.Api.Discovery.Contracts;

namespace ReelNest.Api.Discovery;

public static class DiscoverySetup
{
    /// <summary>Search and manifests; offers <see cref="IVideoManifests"/> to the other modules.</summary>
    public static IServiceCollection AddDiscovery(this IServiceCollection services)
    {
        services.AddTransient<SearchService>();
        services.AddTransient<IVideoManifests>(provider => provider.GetRequiredService<SearchService>());
        return services;
    }
}
