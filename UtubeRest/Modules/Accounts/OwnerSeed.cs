using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace UtubeRest.Accounts
{
    /// <summary>
    /// In <c>local</c> mode, makes sure at every start that the owner from <c>.env</c> exists (R52): the user with
    /// <see cref="OwnerUser.Id"/> and the role admin, an account with the e-mail and password, and the login to it.
    /// <c>.env</c> wins: a changed e-mail or password replaces the stored one. Runs after the database is migrated.
    /// </summary>
    internal sealed class OwnerSeed(IServiceProvider services, AuthSettings settings) : IHostedService
    {
        public async Task StartAsync(CancellationToken cancellationToken)
        {
            using var scope = services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AccountsDbContext>();
            var accounts = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser<Guid>>>();
            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

            if (await db.AppUsers.FindAsync([OwnerUser.Id], cancellationToken) is null)
                db.AppUsers.Add(AppUser.Owner());

            var login = await db.Logins.SingleOrDefaultAsync(
                l => l.UserId == OwnerUser.Id && l.Provider == Login.Local, cancellationToken);
            var account = login is null ? null : await accounts.FindByIdAsync(login.Key);
            // An admin may have given this e-mail to a member (USER-1), or someone signed up with it (AUTH-10): it stays theirs
            // until USER-9 lets the owner take it from a sign-up that was never enabled.
            var holder = await accounts.FindByEmailAsync(settings.AdminEmail!);
            if (holder is not null && holder.Id != account?.Id)
                throw new InvalidOperationException(
                    $"ADMIN_EMAIL {settings.AdminEmail} belongs to another user (made by an admin or by sign-up): set the owner's own e-mail in .env");
            if (account is null)
            {
                account = new IdentityUser<Guid> { Id = Guid.NewGuid(), UserName = settings.AdminEmail, Email = settings.AdminEmail };
                Check(await accounts.CreateAsync(account, settings.AdminPassword!));
                if (login is not null)
                    db.Logins.Remove(login);
                db.Logins.Add(Login.For(Login.Local, account.Id.ToString(), OwnerUser.Id));
            }
            else
            {
                if (!string.Equals(account.Email, settings.AdminEmail, StringComparison.Ordinal))
                {
                    Check(await accounts.SetEmailAsync(account, settings.AdminEmail));
                    Check(await accounts.SetUserNameAsync(account, settings.AdminEmail));
                }
                if (!await accounts.CheckPasswordAsync(account, settings.AdminPassword!))
                {
                    Check(await accounts.RemovePasswordAsync(account));
                    Check(await accounts.AddPasswordAsync(account, settings.AdminPassword!));
                }
            }

            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }

        public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

        private static void Check(IdentityResult result)
        {
            if (!result.Succeeded)
                throw new InvalidOperationException(
                    "Cannot set up the owner from ADMIN_EMAIL / ADMIN_PASSWORD: " + string.Join(" ", result.Errors.Select(e => e.Description)));
        }
    }
}
