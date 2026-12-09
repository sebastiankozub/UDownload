using Microsoft.EntityFrameworkCore;

namespace UtubeRest.Profiles
{
    /// <summary>The Profiles module's tables in the app database, all named <c>profiles_...</c> (R42).</summary>
    public sealed class ProfilesDbContext(DbContextOptions<ProfilesDbContext> options) : DbContext(options)
    {
        public const string Prefix = "profiles_";

        public DbSet<Profile> Profiles => Set<Profile>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Profile>(profile =>
            {
                profile.ToTable(Prefix + "profile");
                profile.HasKey(p => p.Id).HasName("pk_" + Prefix + "profile");
                profile.Property(p => p.Id).HasColumnName("id").ValueGeneratedNever();
                profile.Property(p => p.UserId).HasColumnName("user_id");
                profile.Property(p => p.Name).HasColumnName("name").HasMaxLength(ProfileName.MaxLength);
                profile.Property(p => p.NameKey).HasColumnName("name_key").HasMaxLength(ProfileName.MaxLength);
                profile.Property(p => p.CreatedAt).HasColumnName("created_at");
                // A name once per user (R44); also keeps a second "Default" out when two first reads race (R45).
                profile.HasIndex(p => new { p.UserId, p.NameKey }).IsUnique().HasDatabaseName("ix_" + Prefix + "profile_user_name");
            });
        }
    }
}
