namespace ReelNest.Api.Discovery.Contracts
{
    /// <summary>Whether video search would take these source filters and source order (R9), for other modules (R73).</summary>
    public static class SourceFilterCheck
    {
        /// <summary>Throws <see cref="ArgumentException"/> naming what video search refuses: an unknown value, or live with a length.</summary>
        public static void Check(string? uploaded, string? length, IEnumerable<string> features, string? order) =>
            SourceFilter.Create(uploaded, length, string.Join(',', features), order);
    }
}
