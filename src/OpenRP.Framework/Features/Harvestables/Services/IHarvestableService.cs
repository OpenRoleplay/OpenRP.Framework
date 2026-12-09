using OpenRP.Framework.Shared.InteractionPoints.Components;
using SampSharp.Entities;
using SampSharp.Entities.SAMP;
using System.Collections.Generic;

namespace OpenRP.Framework.Features.Harvestables.Services
{
    public interface IHarvestableService
    {
        /// <summary>
        /// True when objects of this model are a registered harvestable plant.
        /// </summary>
        bool IsHarvestableModel(int modelId);

        /// <summary>
        /// The names players can use with /harvest.
        /// </summary>
        IEnumerable<string> GetResourceNames();

        /// <summary>
        /// Turns an entity whose object the caller already created (for example a map spawn handler) into a
        /// harvestable plant, with its interaction point and label in that interior and virtual world (-1 for any).
        /// False when the model isn't harvestable.
        /// </summary>
        bool AddHarvestable(EntityId entityId, int modelId, Vector3 position, int interior, int virtualWorld);

        /// <summary>
        /// Removes the plant and its interaction point from the entity, so AddHarvestable can put them back elsewhere, for example
        /// after an editor move. The entity and its object stay.
        /// </summary>
        void RemoveHarvestable(EntityId entityId);

        /// <summary>
        /// Places a new harvestable plant: its entity, object and text label. False when the model isn't harvestable.
        /// </summary>
        bool CreateHarvestable(int modelId, Vector3 position, Vector3 rotation);

        /// <summary>
        /// Starts harvesting the nearest plant of this resource, if the player can.
        /// </summary>
        void BeginHarvest(Player player, string resourceName);

        /// <summary>
        /// Starts harvesting the plant at this interaction point, if it is one and the player can.
        /// </summary>
        void BeginHarvestAt(Player player, InteractionPoint point);

        /// <summary>
        /// Completes every harvest whose time is up.
        /// </summary>
        void EndFinishedHarvests();
    }
}
