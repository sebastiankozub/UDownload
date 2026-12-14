namespace ReelNest.Api.Host
{
    /// <summary>
    /// How the API's own cookies (profile cookie, session cookie) may travel: over https they may be sent from another
    /// origin (the dev frontend on its own port, with credentials and CORS); over http only same-site (behind the proxy,
    /// where the page and the API share one origin).
    /// </summary>
    public static class BrowserCookie
    {
        public static CookieOptions Apply(CookieOptions options, HttpRequest request)
        {
            options.HttpOnly = true;
            options.Path = "/";
            options.Secure = request.IsHttps;
            options.SameSite = request.IsHttps ? SameSiteMode.None : SameSiteMode.Lax;
            return options;
        }
    }
}
