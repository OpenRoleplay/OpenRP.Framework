using OpenRP.Framework.Features.Characters.Components;
using OpenRP.Framework.Features.Properties.Components;
using SampSharp.Entities.SAMP;
using System.Collections.Generic;

namespace OpenRP.Framework.Features.Properties.Services
{
    /// <summary>
    /// Who owns a property and who may run it. Owners are set by admins in /editproperties; buying and renting don't
    /// exist yet.
    /// </summary>
    public interface IPropertyOwnershipService
    {
        /// <summary>
        /// Whether the player's character may run the property: its owner, or a member of the owning faction whose rank
        /// has faction.properties. Features with things to manage on a property (a fish market's storage) use this one check.
        /// </summary>
        bool IsPlayerPropertyManager(Player player, Property property);

        /// <summary>The same check as <see cref="IsPlayerPropertyManager"/>, for a character (banking works with characters).</summary>
        bool IsCharacterPropertyManager(Character character, Property property);

        /// <summary>Every property the character may run, by name.</summary>
        List<Property> GetPropertiesManagedBy(Character character);

        /// <summary>The owner's name: a character's full name, a faction's name, or "Nobody".</summary>
        string GetOwnerName(Property property);
    }
}
