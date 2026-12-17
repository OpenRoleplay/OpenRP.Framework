using OpenRP.Framework.Features.Properties.Components;
using SampSharp.Entities.SAMP;

using System.Threading.Tasks;

namespace OpenRP.Framework.Features.Properties.Services
{
    public interface IPropertyService
    {
        /// <summary>
        /// Moves the player through the door they're standing at to the door it leads to, or tells them why not.
        /// </summary>
        Task UseNearbyDoor(Player player);

        /// <summary>
        /// Moves the player through this door to the door it leads to, or tells them why not: frozen, with the screen
        /// faded while the interior loads, then publishes the entered and exited events. Ignored while the player is
        /// already going through a door.
        /// </summary>
        Task UseDoor(Player player, PropertyDoor door);

        /// <summary>
        /// The nearest door the player is standing at, in their interior and virtual world, or null when there is none.
        /// </summary>
        PropertyDoor? GetNearbyDoor(Player player);

        /// <summary>
        /// The loaded door with this id, or null.
        /// </summary>
        PropertyDoor? GetDoor(ulong doorId);

        /// <summary>
        /// The door this one leads to: the door it links to, otherwise the door that links to it (each pair stores one
        /// link, so the other door leads back), otherwise null.
        /// </summary>
        PropertyDoor? GetDestinationDoor(PropertyDoor door);

        /// <summary>
        /// The doors whose own link points at this door, by id.
        /// </summary>
        List<PropertyDoor> GetDoorsLinkingTo(PropertyDoor door);

        /// <summary>
        /// The virtual world the door is in: 0 outside, otherwise the virtual world of its property.
        /// </summary>
        int GetDoorVirtualWorld(PropertyDoor door);

        /// <summary>
        /// Puts the player at the door, in its interior and virtual world, facing the way the door faces.
        /// </summary>
        void MovePlayerToDoor(Player player, PropertyDoor door);

        /// <summary>
        /// Puts the door's interaction point (its label, range, Y and /enter) where the door is now, replacing the one
        /// it had. Called whenever the door or its property loads or changes.
        /// </summary>
        void SetDoorPoint(PropertyDoor door);

        /// <summary>
        /// Removes the door's interaction point and its label.
        /// </summary>
        void RemoveDoorPoint(PropertyDoor door);
    }
}
