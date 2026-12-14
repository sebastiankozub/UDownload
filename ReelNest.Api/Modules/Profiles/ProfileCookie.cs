using ReelNest.Api.Host;

namespace ReelNest.Api.Profiles
{
    /// <summary>
    /// The profile cookie: the id of the profile a browser picked, kept by the browser, never by the user's data.
    /// It is a hint: whoever reads it checks it against the current user's profiles (R47, R50).
    /// </summary>
    public static class ProfileCookie
    {
        public const string Name = "reelnest_profile";

        /// <summary>The cookie's name before the app was called ReelNest; moved to <see cref="Name"/> when a browser sends it (R88).</summary>
        public const string OldName = "udownload_profile";

        /// <summary>
        /// The profile id the request's cookies name; null when there is none or it is not an id.
        /// A browser that still sends the old cookie gets it deleted, and its id written under <see cref="Name"/> as the
        /// response starts, unless the response writes the cookie itself (a switch) (R88).
        /// </summary>
        public static Guid? Read(HttpRequest request)
        {
            var (id, moveOld) = Choose(request.Cookies[Name], request.Cookies[OldName]);
            if (request.Cookies.ContainsKey(OldName))
            {
                var response = request.HttpContext.Response;
                response.Cookies.Delete(OldName, BrowserCookie.Apply(new CookieOptions(), request));
                if (moveOld && id is { } moved)
                    response.OnStarting(() =>
                    {
                        if (!response.Headers.SetCookie.Any(value => value?.StartsWith(Name + "=") == true))
                            Write(response, moved);
                        return Task.CompletedTask;
                    });
            }
            return id;
        }

        /// <summary>
        /// R88: the id the cookies name (the new cookie wins whenever it is sent, even when it is no id),
        /// and whether the old cookie's id is to be written under the new name.
        /// </summary>
        public static (Guid? Id, bool MoveOld) Choose(string? current, string? old) =>
            current is not null ? (Parse(current), false)
            : Parse(old) is { } id ? (id, true)
            : (null, false);

        private static Guid? Parse(string? value) => Guid.TryParse(value, out var id) ? id : null;

        /// <summary>Remembers <paramref name="id"/> for a year, sent as <see cref="BrowserCookie"/> says.</summary>
        public static void Write(HttpResponse response, Guid id) =>
            response.Cookies.Append(Name, id.ToString(),
                BrowserCookie.Apply(new CookieOptions { MaxAge = TimeSpan.FromDays(365) }, response.HttpContext.Request));
    }
}
