using ReelNest.Api.Host;

namespace ReelNest.Api.Profiles
{
    /// <summary>Registers the Profiles module (decision 005); the screens come with USER-7.</summary>
    public static class ProfilesSetup
    {
        public static IServiceCollection AddProfiles(this IServiceCollection services) =>
            services.AddModuleDatabase<ProfilesDbContext>(ProfilesDbContext.Prefix)
                .AddScoped<ProfileStore>()
                .AddScoped<ThemeStore>()
                .AddSingleton<ThemeSetting>();
    }
}
