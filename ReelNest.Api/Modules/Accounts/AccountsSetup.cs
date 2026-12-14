using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using ReelNest.Api.Host;
using ReelNest.Api.Accounts.Contracts;

namespace ReelNest.Api.Accounts
{
    /// <summary>
    /// The auth mode the API runs in and, in <c>local</c> mode, the owner's e-mail and password and the sign-up setting from <c>.env</c>; read once at start.
    /// </summary>
    public sealed record AuthSettings(
        AuthMode Mode, string? AdminEmail = null, string? AdminPassword = null, SignUpMode SignUp = SignUpMode.Approval)
    {
        public const int MinPasswordLength = 8;

        /// <summary>Reads and checks the settings (R40, R51, R67): <c>local</c> needs the owner's e-mail and a password long enough, and a known <c>LOCAL_SIGNUP</c>.</summary>
        public static AuthSettings Read(IConfiguration configuration)
        {
            var mode = AuthModeSetting.Read(configuration);
            if (mode != AuthMode.Local)
                return new AuthSettings(mode);

            var email = AuthModeSetting.Setting(configuration, "Auth:AdminEmail", "ADMIN_EMAIL")?.Trim();
            var password = AuthModeSetting.Setting(configuration, "Auth:AdminPassword", "ADMIN_PASSWORD");
            if (string.IsNullOrEmpty(email))
                throw new InvalidOperationException("ADMIN_EMAIL is required in local mode");
            if (string.IsNullOrEmpty(password))
                throw new InvalidOperationException("ADMIN_PASSWORD is required in local mode");
            if (password.Length < MinPasswordLength)
                throw new InvalidOperationException($"ADMIN_PASSWORD needs at least {MinPasswordLength} characters");
            return new AuthSettings(mode, email, password, ReadSignUp(AuthModeSetting.Setting(configuration, "Auth:SignUp", "LOCAL_SIGNUP")));
        }

        /// <summary><c>LOCAL_SIGNUP</c> (R67): missing or blank is <c>approval</c>; case and surrounding spaces do not matter.</summary>
        private static SignUpMode ReadSignUp(string? value) => (value?.Trim().ToLowerInvariant() ?? "") switch
        {
            "" or "approval" => SignUpMode.Approval,
            "off" => SignUpMode.Off,
            "open" => SignUpMode.Open,
            _ => throw new InvalidOperationException($"Unknown LOCAL_SIGNUP '{value}'; use off, approval or open"),
        };
    }

    /// <summary>
    /// Registers the Accounts module. Only the authentication scheme differs per mode;
    /// <see cref="ICurrentUser"/> and authorization are the same in every mode (decision 003).
    /// </summary>
    public static class AccountsSetup
    {
        public static IServiceCollection AddAccounts(this IServiceCollection services, IConfiguration configuration)
        {
            var settings = AuthSettings.Read(configuration);
            services.AddSingleton(settings);

            // In every mode, so the tables are ready when none becomes local; in none they stay empty.
            services.AddModuleDatabase<AccountsDbContext>(AccountsDbContext.Prefix);
            // Only the scheme differs per mode (R54): none makes every request the Owner, local reads the session cookie.
            if (settings.Mode == AuthMode.Local)
                AddLocalAccounts(services);
            else
                services.AddAuthentication(NoneAuthHandler.Scheme)
                    .AddScheme<AuthenticationSchemeOptions, NoneAuthHandler>(NoneAuthHandler.Scheme, null);

            // Every endpoint requires a signed-in user (R41); in none mode every request is the Owner.
            services.AddAuthorizationBuilder()
                .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

            services.AddHttpContextAccessor();
            services.AddScoped<ICurrentUser>(provider => new CurrentUser(
                provider.GetRequiredService<IHttpContextAccessor>().HttpContext?.User
                ?? throw new InvalidOperationException("The current user is read only during a request.")));

            return services;
        }

        /// <summary>
        /// <c>local</c> mode: Identity accounts in the app database, the owner from <c>.env</c> (R52), and the session cookie:
        /// 14 days, renewed while used, checked against the stored user on every request, and 401 / 403 instead of redirects (R41).
        /// </summary>
        private static void AddLocalAccounts(IServiceCollection services)
        {
            services.AddAuthentication(LocalSignIn.Scheme)
                .AddCookie(LocalSignIn.Scheme, options =>
                {
                    options.Cookie.Name = SessionCookieManager.Name;
                    options.CookieManager = new SessionCookieManager();
                    options.ExpireTimeSpan = TimeSpan.FromDays(14);
                    options.SlidingExpiration = true;
                    options.Events.OnRedirectToLogin = context => Answer(context.Response, StatusCodes.Status401Unauthorized);
                    options.Events.OnRedirectToAccessDenied = context => Answer(context.Response, StatusCodes.Status403Forbidden);
                    // Disabled users, password resets and role changes take effect on the next request (R58-R60).
                    options.Events.OnValidatePrincipal = SessionCheck.ValidateAsync;
                });
            services.AddScoped<LocalSignIn>();
            services.AddScoped<UserAdmin>();

            services.AddIdentityCore<IdentityUser<Guid>>(options =>
                {
                    options.Lockout.MaxFailedAccessAttempts = 5;
                    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
                    options.Lockout.AllowedForNewUsers = true;
                    options.User.RequireUniqueEmail = true;
                    // The user name is the e-mail, which UserRules checks: any character an e-mail may have (R57).
                    options.User.AllowedUserNameCharacters = null;
                    options.Password.RequiredLength = AuthSettings.MinPasswordLength;
                    options.Password.RequireDigit = false;
                    options.Password.RequireLowercase = false;
                    options.Password.RequireUppercase = false;
                    options.Password.RequireNonAlphanumeric = false;
                    options.Password.RequiredUniqueChars = 1;
                })
                .AddEntityFrameworkStores<AccountsDbContext>();

            // After AppDatabaseStartup (registered with the database above): hosted services start in order.
            services.AddHostedService<OwnerSeed>();
        }

        private static Task Answer(HttpResponse response, int status)
        {
            response.StatusCode = status;
            return Task.CompletedTask;
        }
    }
}
