using ReelNest.Api.Discovery.Contracts;

namespace ReelNest.Api.Profiles
{
    /// <summary>
    /// What a profile's search pages start with (USER-10): video search's source filters and source order,
    /// and the sort of the video lists. Named values only; each may be unset (R85).
    /// </summary>
    public sealed record SearchDefaults(string? Uploaded, string? Length, IReadOnlyList<string> Features, string? Order, string? Sort, string? SortDirection)
    {
        public static readonly SearchDefaults None = new(null, null, [], null, null, null);

        /// <summary>The video lists' sort keys besides relevance, which is unset.</summary>
        public static readonly IReadOnlyList<string> SortKeys = ["views", "date", "duration", "title"];

        public static readonly IReadOnlyList<string> SortDirections = ["asc", "desc"];

        /// <summary>
        /// The search defaults in lower case; refuses what video search would not take (R9) and an unknown sort (R85).
        /// Null, empty or relevance leaves a field unset.
        /// </summary>
        public static SearchDefaults Parse(string? uploaded, string? length, IEnumerable<string>? features, string? order, string? sort, string? sortDirection)
        {
            var period = Word(uploaded);
            var size = Word(length);
            var chosen = (features ?? []).Select(Word).OfType<string>().Distinct().ToList();
            var sortBy = Word(order) is "relevance" ? null : Word(order);
            try
            {
                SourceFilterCheck.Check(period, size, chosen, sortBy);
            }
            catch (ArgumentException refused)
            {
                throw new ProfileRefused(ProfileRefusal.InvalidSearchDefaults, refused.Message);
            }

            var key = Word(sort) is "relevance" ? null : Word(sort);
            if (key is not null && !SortKeys.Contains(key))
                throw new ProfileRefused(ProfileRefusal.InvalidSearchDefaults, "The sort is relevance, views, date, duration or title");

            var direction = Word(sortDirection);
            if (direction is not null && !SortDirections.Contains(direction))
                throw new ProfileRefused(ProfileRefusal.InvalidSearchDefaults, "The sort direction is asc or desc");

            return new(period, size, chosen, sortBy, key, key is null ? null : direction ?? FirstDirection(key));
        }

        /// <summary>Equal when every field is, features in the same order.</summary>
        public bool Equals(SearchDefaults? other) =>
            other is not null && Uploaded == other.Uploaded && Length == other.Length && Order == other.Order
            && Sort == other.Sort && SortDirection == other.SortDirection && Features.SequenceEqual(other.Features);

        public override int GetHashCode() => HashCode.Combine(Uploaded, Length, Order, Sort, SortDirection, Features.Count);

        /// <summary>As a first click on the list's header: title A to Z, the others highest first.</summary>
        private static string FirstDirection(string key) => key == "title" ? "asc" : "desc";

        private static string? Word(string? text) =>
            string.IsNullOrWhiteSpace(text) ? null : text.Trim().ToLowerInvariant();
    }
}
