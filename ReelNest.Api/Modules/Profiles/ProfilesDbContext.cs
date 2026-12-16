using Microsoft.EntityFrameworkCore;

namespace ReelNest.Api.Profiles
{
    /// <summary>The Profiles module's tables in the app database, all named <c>profiles_...</c> (R42).</summary>
    public sealed class ProfilesDbContext(DbContextOptions<ProfilesDbContext> options) : DbContext(options)
    {
        public const string Prefix = "profiles_";

        public DbSet<Profile> Profiles => Set<Profile>();

        /// <summary>The install's themes, built-in and own (R76).</summary>
        public DbSet<Theme> Themes => Set<Theme>();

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
                // No foreign key: a deleted theme's id is never reused, so a profile naming it follows the default (R80).
                profile.Property(p => p.ThemeId).HasColumnName("theme_id").HasMaxLength(64);
                profile.Property(p => p.DownloadKind).HasColumnName("download_kind").HasMaxLength(8);
                profile.Property(p => p.MaxHeight).HasColumnName("max_height");
                profile.Property(p => p.Container).HasColumnName("container").HasMaxLength(8);
                profile.Property(p => p.SearchUploaded).HasColumnName("search_uploaded").HasMaxLength(8);
                profile.Property(p => p.SearchLength).HasColumnName("search_length").HasMaxLength(8);
                profile.Property(p => p.SearchFeatures).HasColumnName("search_features").HasMaxLength(64);
                profile.Property(p => p.SearchOrder).HasColumnName("search_order").HasMaxLength(8);
                profile.Property(p => p.SortKey).HasColumnName("sort_key").HasMaxLength(16);
                profile.Property(p => p.SortDirection).HasColumnName("sort_direction").HasMaxLength(4);
                profile.Property(p => p.LibraryByVideo).HasColumnName("library_by_video");
                profile.Ignore(p => p.Defaults);
                profile.Ignore(p => p.SearchDefaults);
                profile.Ignore(p => p.LibraryGrouping);
                // A name once per user (R44); also keeps a second "Default" out when two first reads race (R45).
                profile.HasIndex(p => new { p.UserId, p.NameKey }).IsUnique().HasDatabaseName("ix_" + Prefix + "profile_user_name");
            });

            modelBuilder.Entity<Theme>(theme =>
            {
                theme.ToTable(Prefix + "theme");
                theme.HasKey(t => t.Id).HasName("pk_" + Prefix + "theme");
                theme.Property(t => t.Id).HasColumnName("id").HasMaxLength(64).ValueGeneratedNever();
                theme.Property(t => t.Name).HasColumnName("name").HasMaxLength(ProfileName.MaxLength);
                theme.Property(t => t.NameKey).HasColumnName("name_key").HasMaxLength(ProfileName.MaxLength);
                theme.Property(t => t.Primary).HasColumnName("primary_colour").HasMaxLength(7);
                theme.Property(t => t.Tertiary).HasColumnName("tertiary_colour").HasMaxLength(7);
                theme.Property(t => t.BuiltIn).HasColumnName("built_in");
                theme.Property(t => t.Enabled).HasColumnName("enabled");
                theme.Property(t => t.IsDefault).HasColumnName("is_default");
                theme.Property(t => t.CreatedAt).HasColumnName("created_at");
                // A name once among all themes, built-in or own (R76); also keeps out a second add racing the first.
                theme.HasIndex(t => t.NameKey).IsUnique().HasDatabaseName("ix_" + Prefix + "theme_name");
                // The built-ins are rows from the start, so disabling one or making it the default is a plain update.
                theme.HasData(BuiltInThemes.Create());
            });
        }
    }
}
