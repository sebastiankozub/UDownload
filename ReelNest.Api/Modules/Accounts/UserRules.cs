using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Text;

namespace ReelNest.Api.Accounts
{
    /// <summary>What an admin may set on a user (R57): name, e-mail, password and role, each checked on its own.</summary>
    public static class UserRules
    {
        public const int MaxNameLength = 100;
        public const int MaxEmailLength = 256;

        /// <summary>Trims the name; 1 to 100 characters as the user sees them, and no more than the column holds.</summary>
        public static string Name(string? text)
        {
            var value = text?.Trim().Normalize(NormalizationForm.FormC) ?? "";
            var length = new StringInfo(value).LengthInTextElements;
            if (length is 0 or > MaxNameLength || value.Length > MaxNameLength)
                throw Invalid("name", $"A name has 1 to {MaxNameLength} characters");
            return value;
        }

        /// <summary>Trims the e-mail; refuses one that is not an e-mail address (also one with spaces inside).</summary>
        public static string Email(string? text)
        {
            var value = text?.Trim() ?? "";
            if (value.Length > MaxEmailLength || !value.Contains('@') || value.Any(char.IsWhiteSpace)
                || !new EmailAddressAttribute().IsValid(value))
                throw Invalid("email", "The e-mail is not an e-mail address");
            return value;
        }

        /// <summary>At least <see cref="AuthSettings.MinPasswordLength"/> characters, no composition rules.</summary>
        public static string Password(string? text)
        {
            if (text is null || text.Length < AuthSettings.MinPasswordLength)
                throw Invalid("password", $"A password has at least {AuthSettings.MinPasswordLength} characters");
            return text;
        }

        /// <summary><see cref="AccountClaims.AdminRole"/> or <see cref="AccountClaims.UserRole"/>, nothing else.</summary>
        public static string Role(string? text) =>
            text is AccountClaims.AdminRole or AccountClaims.UserRole
                ? text
                : throw Invalid("role", $"The role is {AccountClaims.AdminRole} or {AccountClaims.UserRole}");

        private static UserRefused Invalid(string field, string message) => new(UserRefusal.InvalidField, $"{field}: {message}");
    }

    /// <summary>Why an admin's change to a user was refused.</summary>
    public enum UserRefusal
    {
        /// <summary>400: a field the rules refuse.</summary>
        InvalidField,

        /// <summary>409: another account has the e-mail.</summary>
        EmailTaken,

        /// <summary>409: the owner cannot be disabled, lose admin or get a password from the app (R61).</summary>
        Owner,
    }

    /// <summary>A change the user rules do not allow; the message is for the admin.</summary>
    public sealed class UserRefused(UserRefusal reason, string message) : Exception(message)
    {
        public UserRefusal Reason { get; } = reason;

        /// <summary>The answer's status: 400 for a refused field, 409 otherwise.</summary>
        public int StatusCode => Reason == UserRefusal.InvalidField ? StatusCodes.Status400BadRequest : StatusCodes.Status409Conflict;
    }
}
