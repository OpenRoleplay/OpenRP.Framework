using OpenRP.Framework.Features.Properties.Components;
using OpenRP.Framework.Features.VirtualWorlds.Services;
using OpenRP.Framework.Shared.Chat.Enums;
using OpenRP.Framework.Shared.Chat.Extensions;
using OpenRP.Framework.Shared.InteractionPoints.Entities;
using OpenRP.Framework.Shared.InteractionPoints.Services;
using SampSharp.Entities;
using SampSharp.Entities.SAMP;
using System.Collections.Generic;
using System.Linq;

namespace OpenRP.Framework.Features.Properties.Services
{
    public class PropertyService : IPropertyService
    {
        private const int OutsideVirtualWorld = 0;
        private const float DoorRange = 3.0f;
        private const string DoorCommand = "/enter";

        private readonly IEntityManager _entityManager;
        private readonly IVirtualWorldManager _virtualWorldManager;
        private readonly IInteractionPointService _interactionPointService;

        public PropertyService(IEntityManager entityManager, IVirtualWorldManager virtualWorldManager, IInteractionPointService interactionPointService)
        {
            _entityManager = entityManager;
            _virtualWorldManager = virtualWorldManager;
            _interactionPointService = interactionPointService;
        }

        public void UseNearbyDoor(Player player)
        {
            PropertyDoor? door = GetNearbyDoor(player);
            if (door == null)
            {
                player.SendPlayerInfoMessage(PlayerInfoMessageType.ERROR, "You are not near any door!");
                return;
            }

            UseDoor(player, door);
        }

        public void UseDoor(Player player, PropertyDoor door)
        {
            PropertyDoor? destinationDoor = GetDestinationDoor(door);
            if (destinationDoor == null)
            {
                player.SendPlayerInfoMessage(PlayerInfoMessageType.ERROR, "This door doesn't lead anywhere.");
                return;
            }

            MovePlayerToDoor(player, destinationDoor);
        }

        public PropertyDoor? GetDestinationDoor(PropertyDoor door)
        {
            ulong? linkedDoorId = door.GetLinkedDoorId();
            if (linkedDoorId.HasValue)
            {
                return GetDoor(linkedDoorId.Value);
            }

            return GetDoorsLinkingTo(door).FirstOrDefault();
        }

        public List<PropertyDoor> GetDoorsLinkingTo(PropertyDoor door)
        {
            return GetDoors().Where(otherDoor => otherDoor.IsLinkedTo(door)).OrderBy(otherDoor => otherDoor.GetId()).ToList();
        }

        public PropertyDoor? GetNearbyDoor(Player player)
        {
            return _interactionPointService.GetNearest<PropertyDoor>(player);
        }

        public PropertyDoor? GetDoor(ulong doorId)
        {
            return GetDoors().FirstOrDefault(door => door.GetId() == doorId);
        }

        public int GetDoorVirtualWorld(PropertyDoor door)
        {
            ulong? insidePropertyId = door.GetInsidePropertyId();
            return insidePropertyId.HasValue ? _virtualWorldManager.GetPropertyVirtualWorld(insidePropertyId.Value) : OutsideVirtualWorld;
        }

        public void MovePlayerToDoor(Player player, PropertyDoor door)
        {
            player.Interior = door.GetInterior();
            player.VirtualWorld = GetDoorVirtualWorld(door);
            player.Position = door.GetPosition();
            player.Angle = door.GetAngle();
        }

        public void SetDoorPoint(PropertyDoor door)
        {
            _interactionPointService.SetPoint(door.Entity, new InteractionPointOptions
            {
                Position = door.GetPosition(),
                Interior = door.GetInterior(),
                VirtualWorld = GetDoorVirtualWorld(door),
                Range = DoorRange,
                Prompt = door.GetLabelText(),
                CommandHint = DoorCommand,
            });
        }

        public void RemoveDoorPoint(PropertyDoor door)
        {
            _interactionPointService.RemovePoint(door.Entity);
        }

        /// <summary>
        /// Deleted doors stay loaded until the next save, but are already gone from the game.
        /// </summary>
        private IEnumerable<PropertyDoor> GetDoors()
        {
            return _entityManager.GetComponents<PropertyDoor>().Where(door => !door.IsDeleted());
        }
    }
}
