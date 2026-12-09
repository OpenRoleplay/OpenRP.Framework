using SampSharp.Entities.SAMP;

namespace OpenRP.Framework.Shared.InteractionPoints.Entities
{
    /// <summary>
    /// A feature that sometimes needs Y for itself, such as landing a fish. Y asks every claim first and only uses an
    /// interaction point when none of them took the key. Register an implementation as a singleton
    /// <c>IInteractionKeyClaim</c> in the feature's own <c>Add…()</c>.
    /// </summary>
    public interface IInteractionKeyClaim
    {
        /// <summary>Uses Y for the feature when it needs the key right now, and says whether it did.</summary>
        bool TryUseInteractionKey(Player player);
    }
}
