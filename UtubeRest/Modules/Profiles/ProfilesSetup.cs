using UtubeRest.Host;

namespace UtubeRest.Profiles
{
    /// <summary>Registers the Profiles module (decision 005); its tables come with USER-3.</summary>
    public static class ProfilesSetup
    {
        public static IServiceCollection AddProfiles(this IServiceCollection services) =>
            services.AddModuleDatabase<ProfilesDbContext>(ProfilesDbContext.Prefix);
    }
}
