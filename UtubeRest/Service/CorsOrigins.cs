namespace UtubeRest.Service
{
    /// <summary>The browser origins allowed to call the API: <c>Cors:AllowedOrigins</c> plus <c>Cors:FrontOrigin</c> (set from <c>.env</c>).</summary>
    public static class CorsOrigins
    {
        public static string[] From(IConfiguration settings)
        {
            var allowed = settings.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
            var front = settings["Cors:FrontOrigin"];

            return allowed
                .Append(front)
                .Where(origin => !string.IsNullOrWhiteSpace(origin))
                .Select(origin => origin!.Trim().TrimEnd('/'))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();
        }
    }
}
