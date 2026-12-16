namespace OpenRP.Framework.Features.Accounts.Enums
{
    public enum AccountCreationResult
    {
        Created,

        /// <summary>Someone else took the username while the player was registering.</summary>
        UsernameTaken,

        Failed
    }
}
