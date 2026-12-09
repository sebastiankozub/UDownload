using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;

namespace UtubeRest.Accounts
{
    /// <summary>The auth mode the API runs in, read once at start.</summary>
    public sealed record AuthSettings(AuthMode Mode);

    /// <summary>
    /// Registers the Accounts module. Only the authentication scheme differs per mode;
    /// <see cref="ICurrentUser"/> and authorization are the same in every mode (decision 003).
    /// </summary>
    public static class AccountsSetup
    {
        public static IServiceCollection AddAccounts(this IServiceCollection services, IConfiguration configuration)
        {
            var mode = AuthModeSetting.Read(configuration[AuthModeSetting.Key]);
            services.AddSingleton(new AuthSettings(mode));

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
    }
}
