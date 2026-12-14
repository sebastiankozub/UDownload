using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace ReelNest.Api.Accounts
{
    /// <summary>
    /// The Accounts module's tables in the app database, all named <c>accounts_...</c> (R42): our users and logins,
    /// and the Identity accounts of <c>local</c> mode (no Identity role tables: the role is on <see cref="AppUser"/>).
    /// </summary>
    public sealed class AccountsDbContext(DbContextOptions<AccountsDbContext> options)
        : IdentityUserContext<IdentityUser<Guid>, Guid>(options)
    {
        public const string Prefix = "accounts_";

        public DbSet<AppUser> AppUsers => Set<AppUser>();

        public DbSet<Login> Logins => Set<Login>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<AppUser>(user =>
            {
                user.ToTable(Prefix + "user");
                user.HasKey(u => u.Id).HasName("pk_" + Prefix + "user");
                user.Property(u => u.Id).HasColumnName("id").ValueGeneratedNever();
                user.Property(u => u.Name).HasColumnName("name").HasMaxLength(100);
                user.Property(u => u.Role).HasColumnName("role").HasMaxLength(20);
                user.Property(u => u.Enabled).HasColumnName("enabled");
                user.Property(u => u.Waiting).HasColumnName("waiting");
            });

            modelBuilder.Entity<Login>(login =>
            {
                login.ToTable(Prefix + "login");
                login.HasKey(l => new { l.Provider, l.Key }).HasName("pk_" + Prefix + "login");
                login.Property(l => l.Provider).HasColumnName("provider").HasMaxLength(20);
                login.Property(l => l.Key).HasColumnName("key").HasMaxLength(200);
                login.Property(l => l.UserId).HasColumnName("user_id");
                // At most one login per provider and user (decision 005).
                login.HasIndex(l => new { l.UserId, l.Provider }).IsUnique().HasDatabaseName("ix_" + Prefix + "login_user_provider");
                login.HasOne<AppUser>().WithMany().HasForeignKey(l => l.UserId).HasConstraintName("fk_" + Prefix + "login_user");
            });

            // The Identity side of local mode: an account per person, found by e-mail.
            modelBuilder.Entity<IdentityUser<Guid>>().ToTable(Prefix + "identity_account");
            modelBuilder.Entity<IdentityUserClaim<Guid>>().ToTable(Prefix + "identity_claim");
            modelBuilder.Entity<IdentityUserLogin<Guid>>().ToTable(Prefix + "identity_login");
            modelBuilder.Entity<IdentityUserToken<Guid>>().ToTable(Prefix + "identity_token");
        }
    }
}
