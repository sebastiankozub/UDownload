using System.Globalization;
using System.Text;

namespace ReelNest.Api.Profiles
{
    /// <summary>A profile's name (R44).</summary>
    public sealed record ProfileName
    {
        public const int MaxLength = 40;

        private ProfileName(string value) => Value = value;

        public string Value { get; }

        /// <summary>The name in lower case (the name is already in composed form): two names with the same key clash (R44).</summary>
        public string Key => Value.ToLowerInvariant();

        /// <summary>Trims the spaces around <paramref name="text"/>; refuses an empty or too long name.</summary>
        public static ProfileName Parse(string? text) =>
            TryClean(text, out var value)
                ? new ProfileName(value)
                : throw new ProfileRefused(ProfileRefusal.InvalidName, $"A profile name has 1 to {MaxLength} characters");

        /// <summary>The trimmed name in composed form; false when it is empty or too long. Theme names follow it too (R76).</summary>
        internal static bool TryClean(string? text, out string value)
        {
            // Composed form, so "e" + accent and the one-piece letter are the same name; length counts what the user sees.
            value = text?.Trim().Normalize(NormalizationForm.FormC) ?? "";
            var length = new StringInfo(value).LengthInTextElements;
            return length is > 0 and <= MaxLength;
        }
    }

    /// <summary>Why a change to a user's profiles was refused.</summary>
    public enum ProfileRefusal
    {
        InvalidName,
        DuplicateName,
        LastProfile,
        UnknownTheme,
        DisabledTheme,
        InvalidDownloadKind,
        InvalidMaxHeight,
        InvalidContainer,
        InvalidSearchDefaults,
    }

    /// <summary>A change the profile rules do not allow; the message is for the user.</summary>
    public sealed class ProfileRefused(ProfileRefusal reason, string message) : Exception(message)
    {
        public ProfileRefusal Reason { get; } = reason;
    }
}
