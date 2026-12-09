using System.Globalization;
using System.Text;

namespace UtubeRest.Profiles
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
        public static ProfileName Parse(string? text)
        {
            // Composed form, so "e" + accent and the one-piece letter are the same name; length counts what the user sees.
            var value = text?.Trim().Normalize(NormalizationForm.FormC) ?? "";
            var length = new StringInfo(value).LengthInTextElements;
            if (length is 0 or > MaxLength)
                throw new ProfileRefused(ProfileRefusal.InvalidName, $"A profile name has 1 to {MaxLength} characters");
            return new ProfileName(value);
        }
    }

    /// <summary>Why a change to a user's profiles was refused.</summary>
    public enum ProfileRefusal
    {
        InvalidName,
        DuplicateName,
        LastProfile,
    }

    /// <summary>A change the profile rules do not allow; the message is for the user.</summary>
    public sealed class ProfileRefused(ProfileRefusal reason, string message) : Exception(message)
    {
        public ProfileRefusal Reason { get; } = reason;
    }
}
