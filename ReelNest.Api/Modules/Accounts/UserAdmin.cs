using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ReelNest.Api.Accounts
{
    /// <summary>
    /// What an admin does with the users of <c>local</c> mode (R57-R61): list, create, enable and disable,
    /// change role, reset password. Each change reads and writes in one transaction, which on SQLite starts with
    /// <c>BEGIN IMMEDIATE</c>, so two requests cannot both pass a rule on what the other has not saved yet.
    /// </summary>
    internal sealed class UserAdmin(AccountsDbContext db, UserManager<IdentityUser<Guid>> accounts)
    {
        /// <summary>Every user with the e-mail of their local account, sorted by name.</summary>
        public async Task<List<UserView>> ListAsync(CancellationToken cancellationToken)
        {
            // A family is a few rows: matched here, since SQLite keeps a Guid as upper-case text and a login key in lower case.
            var users = await db.AppUsers.ToListAsync(cancellationToken);
            var logins = await db.Logins.Where(l => l.Provider == Login.Local).ToDictionaryAsync(l => l.UserId, l => l.Key, cancellationToken);
            var emails = await db.Users.ToDictionaryAsync(a => a.Id.ToString(), a => a.Email, cancellationToken);
            return users
                .Select(user => View(user, logins.TryGetValue(user.Id, out var key) ? emails.GetValueOrDefault(key) : null))
                .OrderBy(u => u.Name, StringComparer.CurrentCultureIgnoreCase)
                .ToList();
        }

        /// <summary>A user, their account and the login to it, all or nothing (R57).</summary>
        public async Task<UserView> CreateAsync(string? name, string? email, string? password, string? role, CancellationToken cancellationToken) =>
            (await CreateAsync(name, email, password, role, enabled: true, cancellationToken)).View;

        /// <summary>
        /// A sign-up (R68): a member, enabled or not as the sign-up setting says, under the same rules and in the same
        /// transaction as an admin's create. An enabled one comes back with the session of the user just created
        /// (not a second sign-in check, which could find the account changed meanwhile); a disabled one with none.
        /// </summary>
        public async Task<ClaimsPrincipal?> SignUpAsync(string? name, string? email, string? password, bool enabled,
            CancellationToken cancellationToken)
        {
            var (_, user, account) = await CreateAsync(name, email, password, AccountClaims.UserRole, enabled, cancellationToken);
            return user.Enabled ? LocalSignIn.Principal(user, account.SecurityStamp) : null;
        }

        private Task<(UserView View, AppUser User, IdentityUser<Guid> Account)> CreateAsync(string? name, string? email, string? password, string? role, bool enabled,
            CancellationToken cancellationToken)
        {
            var validName = UserRules.Name(name);
            var validEmail = UserRules.Email(email);
            var validPassword = UserRules.Password(password);
            var validRole = UserRules.Role(role);

            return WriteAsync(async () =>
            {
                if (await accounts.FindByEmailAsync(validEmail) is not null)
                    throw EmailTaken();

                var account = new IdentityUser<Guid> { Id = Guid.NewGuid(), UserName = validEmail, Email = validEmail };
                var created = await accounts.CreateAsync(account, validPassword);
                if (!created.Succeeded)
                    throw created.Errors.Any(e => e.Code is "DuplicateEmail" or "DuplicateUserName")
                        ? EmailTaken()
                        : new UserRefused(UserRefusal.InvalidField, string.Join(" ", created.Errors.Select(e => e.Description)));

                // Only a sign-up is ever created not enabled, and it then waits for an admin (R69).
                var user = enabled ? AppUser.New(validName, validRole) : AppUser.WaitingSignUp(validName, validRole);
                db.AppUsers.Add(user);
                db.Logins.Add(Login.For(Login.Local, account.Id.ToString(), user.Id));
                await db.SaveChangesAsync(cancellationToken);
                return (View(user, account.Email), user, account);
            }, cancellationToken);
        }

        /// <summary>
        /// Disables or enables a user (R58); false for no such user. Both end the user's sessions (a new security stamp),
        /// so a cookie from before a disable is not good again after the enable.
        /// </summary>
        public Task<bool> SetEnabledAsync(Guid id, bool? enabled, CancellationToken cancellationToken)
        {
            var value = enabled ?? throw new UserRefused(UserRefusal.InvalidField, "enabled: true or false is needed");
            return ChangeAsync(id, async (user, account) =>
            {
                if (user.IsOwner && !value)
                    throw OwnerRefused("The owner cannot be disabled");
                user.SetEnabled(value);
                await db.SaveChangesAsync(cancellationToken);
                if (account is not null)
                    Check(await accounts.UpdateSecurityStampAsync(account));
            }, cancellationToken);
        }

        /// <summary>Makes a user admin or member (R60); false for no such user. The session check reads it on the next request.</summary>
        public Task<bool> SetRoleAsync(Guid id, string? role, CancellationToken cancellationToken)
        {
            var validRole = UserRules.Role(role);
            return ChangeAsync(id, async (user, _) =>
            {
                if (user.IsOwner && validRole != AccountClaims.AdminRole)
                    throw OwnerRefused("The owner stays admin");
                user.SetRole(validRole);
                await db.SaveChangesAsync(cancellationToken);
            }, cancellationToken);
        }

        /// <summary>Gives a user a new password (R59): ends their sessions and clears a lockout; false for no such user.</summary>
        public Task<bool> SetPasswordAsync(Guid id, string? password, CancellationToken cancellationToken)
        {
            var validPassword = UserRules.Password(password);
            return ChangeAsync(id, async (user, account) =>
            {
                if (user.IsOwner)
                    throw OwnerRefused("The owner's password comes from ADMIN_PASSWORD in .env");
                if (account is null)
                    throw new UserRefused(UserRefusal.InvalidField, "password: This user has no password to reset");
                Check(await accounts.RemovePasswordAsync(account));
                var added = await accounts.AddPasswordAsync(account, validPassword);
                if (!added.Succeeded)
                    throw new UserRefused(UserRefusal.InvalidField, "password: " + string.Join(" ", added.Errors.Select(e => e.Description)));
                Check(await accounts.SetLockoutEndDateAsync(account, null));
                Check(await accounts.ResetAccessFailedCountAsync(account));
                Check(await accounts.UpdateSecurityStampAsync(account));
            }, cancellationToken);
        }

        /// <summary>Loads the user and their local account and changes them in one transaction; false for no such user.</summary>
        private Task<bool> ChangeAsync(Guid id, Func<AppUser, IdentityUser<Guid>?, Task> change, CancellationToken cancellationToken) =>
            WriteAsync(async () =>
            {
                var user = await db.AppUsers.FindAsync([id], cancellationToken);
                if (user is null)
                    return false;

                var key = await db.Logins
                    .Where(l => l.UserId == id && l.Provider == Login.Local)
                    .Select(l => l.Key)
                    .SingleOrDefaultAsync(cancellationToken);
                var account = key is null ? null : await accounts.FindByIdAsync(key);
                await change(user, account);
                return true;
            }, cancellationToken);

        private static void Check(IdentityResult result)
        {
            if (!result.Succeeded)
                throw new InvalidOperationException(string.Join(" ", result.Errors.Select(e => e.Description)));
        }

        private async Task<T> WriteAsync<T>(Func<Task<T>> change, CancellationToken cancellationToken)
        {
            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
            var result = await change();
            await transaction.CommitAsync(cancellationToken);
            return result;
        }

        /// <summary>R61: so there is always an admin, and the owner's password stays the one in <c>.env</c> (R52).</summary>
        private static UserRefused OwnerRefused(string message) => new(UserRefusal.Owner, message);

        private static UserRefused EmailTaken() => new(UserRefusal.EmailTaken, "email: Another user has this e-mail");

        private static UserView View(AppUser user, string? email) =>
            new(user.Id, user.Name, email ?? "", user.Role, user.Enabled, user.IsOwner, user.Waiting);
    }

    public sealed record UserView(Guid Id, string Name, string Email, string Role, bool Enabled, bool Owner, bool Waiting);
}
