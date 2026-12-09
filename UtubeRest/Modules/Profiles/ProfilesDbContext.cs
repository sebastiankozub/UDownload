using Microsoft.EntityFrameworkCore;

namespace UtubeRest.Profiles
{
    /// <summary>The Profiles module's tables in the app database, all named <c>profiles_...</c> (R42).</summary>
    public sealed class ProfilesDbContext(DbContextOptions<ProfilesDbContext> options) : DbContext(options)
    {
        public const string Prefix = "profiles_";
    }
}
