using OpenRP.Framework.Shared.InteractionPoints.Components;
using OpenRP.Framework.Shared.InteractionPoints.Entities;
using SampSharp.Entities;
using SampSharp.Entities.SAMP;
using System.Collections.Generic;

namespace OpenRP.Framework.Shared.InteractionPoints.Services
{
    public interface IInteractionPointService
    {
        /// <summary>
        /// Puts a point on the feature's entity, or replaces the one it has, with its label and optional marker. Call it
        /// whenever the feature's data loads or changes, so the point always matches it.
        /// </summary>
        InteractionPoint SetPoint(EntityId entity, InteractionPointOptions options);

        /// <summary>Removes the point, its label and its marker from the entity, and leaves the feature's components alone.</summary>
        void RemovePoint(EntityId entity);

        /// <summary>The points the player is in range of, nearest first.</summary>
        IReadOnlyList<InteractionPoint> GetPointsInRange(Player player);

        /// <summary>The feature component of the nearest point in range whose entity has one, or null.</summary>
        T? GetNearest<T>(Player player) where T : Component;

        /// <summary>
        /// Y was pressed: a feature that claims the key (landing a fish) gets it first, otherwise the player uses the
        /// nearest point.
        /// </summary>
        void UseInteractionKey(Player player);

        /// <summary>
        /// Publishes <c>OnPlayerInteracted</c> for the nearest point, or lets the player choose when
        /// several points share the spot. Does nothing in a vehicle, without a character or away from points.
        /// </summary>
        void InteractAtNearestPoint(Player player);
    }
}
