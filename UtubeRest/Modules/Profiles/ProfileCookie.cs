namespace UtubeRest.Profiles
{
    /// <summary>
    /// The profile cookie: the id of the profile a browser picked, kept by the browser, never by the user's data.
    /// It is a hint: whoever reads it checks it against the current user's profiles (R47, R50).
    /// </summary>
    public static class ProfileCookie
    {
        public const string Name = "udownload_profile";

        /// <summary>The profile id the request's cookie names; null when there is none or it is not an id.</summary>
        public static Guid? Read(HttpRequest request) =>
            Guid.TryParse(request.Cookies[Name], out var id) ? id : null;

        /// <summary>
        /// Remembers <paramref name="id"/> for a year. Over https the cookie may be sent from another origin
        /// (the dev frontend on its own port); otherwise it is same-site only (the proxied setup).
        /// </summary>
        public static void Write(HttpResponse response, Guid id) =>
            response.Cookies.Append(Name, id.ToString(), new CookieOptions
            {
                HttpOnly = true,
                MaxAge = TimeSpan.FromDays(365),
                Path = "/",
                Secure = response.HttpContext.Request.IsHttps,
                SameSite = response.HttpContext.Request.IsHttps ? SameSiteMode.None : SameSiteMode.Lax,
            });
    }
}
