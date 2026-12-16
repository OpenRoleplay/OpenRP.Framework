using OpenRP.Framework.Features.Accounts.Enums;
using System.Linq;

namespace OpenRP.Framework.Features.Accounts.Helpers
{
    /// <summary>
    /// The rules for a new account's username, used by the register dialog and the Accounts table.
    /// </summary>
    public static class UsernameRules
    {
        public const int MinLength = 3;
        public const int MaxLength = 24;

        /// <summary>The problem with this username, or null when it's allowed.</summary>
        public static UsernameProblem? GetProblem(string username)
        {
            if (username.Length < MinLength)
            {
                return UsernameProblem.TooShort;
            }
            if (username.Length > MaxLength)
            {
                return UsernameProblem.TooLong;
            }
            if (!HasOnlyAllowedCharacters(username))
            {
                return UsernameProblem.InvalidCharacters;
            }
            return null;
        }

        /// <summary>True when the username has only ASCII letters, digits and underscores.</summary>
        public static bool HasOnlyAllowedCharacters(string username)
        {
            return username.All(c => char.IsAsciiLetterOrDigit(c) || c == '_');
        }
    }
}
