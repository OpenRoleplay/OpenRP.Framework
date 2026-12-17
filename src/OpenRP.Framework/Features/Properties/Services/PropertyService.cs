using OpenRP.Framework.Features.Properties.Components;
using OpenRP.Framework.Features.VirtualWorlds.Services;
using OpenRP.Framework.Shared.Chat.Enums;
using OpenRP.Framework.Shared.Chat.Extensions;
using OpenRP.Framework.Shared.InteractionPoints.Entities;
using OpenRP.Framework.Shared.InteractionPoints.Services;
using OpenRP.Framework.Shared.ScreenFades.Services;
using OpenRP.Framework.Shared.ServerEvents.Entities.EventArgs;
using OpenRP.Framework.Shared.ServerEvents.Services;
using SampSharp.Entities;
using SampSharp.Entities.SAMP;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace OpenRP.Framework.Features.Properties.Services
{
    public class PropertyService : IPropertyService
    {
        private const int OutsideVirtualWorld = 0;
        private const float DoorRange = 3.0f;
        private const string DoorCommand = "/enter";
        // Time for the interior's objects to stream in before the player can move and see again.
        private const int InteriorLoadDelayInMilliseconds = 1000;

        private readonly IEntityManager _entityManager;
        private readonly IVirtualWorldManager _virtualWorldManager;
        private readonly IInteractionPointService _interactionPointService;
        private readonly IScreenFadeService _screenFadeService;
        private readonly IServerEventAggregator _serverEventAggregator;

        public PropertyService(IEntityManager entityManager, IVirtualWorldManager virtualWorldManager, IInteractionPointService interactionPointService,
            IScreenFadeService screenFadeService, IServerEventAggregator serverEventAggregator)
        {
            _entityManager = entityManager;
            _virtualWorldManager = virtualWorldManager;
            _interactionPointService = interactionPointService;
            _screenFadeService = screenFadeService;
            _serverEventAggregator = serverEventAggregator;
        }

        public Task UseNearbyDoor(Player player)
        {
            PropertyDoor? door = GetNearbyDoor(player);
            if (door == null)
            {
                player.SendPlayerInfoMessage(PlayerInfoMessageType.ERROR, "You are not near any door!");
                return Task.CompletedTask;
            }

            return UseDoor(player, door);
        }

        public async Task UseDoor(Player player, PropertyDoor door)
        {
            if (player.GetComponent<PropertyDoorTransition>() != null)
            {
                return;
            }
            PropertyDoor? destinationDoor = GetDestinationDoor(door);
            if (destinationDoor == null)
            {
                player.SendPlayerInfoMessage(PlayerInfoMessageType.ERROR, "This door doesn't lead anywhere.");
                return;
            }

            player.AddComponent<PropertyDoorTransition>();
            try
            {
                await MovePlayerThroughDoor(player, door, destinationDoor);
            }
            finally
            {
                if (player.IsComponentAlive)
                {
                    player.DestroyComponents<PropertyDoorTransition>();
                }
            }
        }

        /// <summary>
        /// Freeze, fade out, move, let the interior load, unfreeze, fade in. Stops when the player leaves on the way.
        /// </summary>
        private async Task MovePlayerThroughDoor(Player player, PropertyDoor door, PropertyDoor destinationDoor)
        {
            player.ToggleControllable(false);
            await _screenFadeService.FadeOut(player);
            if (!player.IsComponentAlive)
            {
                return;
            }

            if (destinationDoor.IsComponentAlive)
            {
                ulong? fromPropertyId = door.IsComponentAlive ? door.GetInsidePropertyId() : null;
                ulong doorId = door.IsComponentAlive ? door.GetId() : destinationDoor.GetId();
                MovePlayerToDoor(player, destinationDoor);
                PublishDoorEvents(player, doorId, fromPropertyId, destinationDoor.GetInsidePropertyId());
            }

            await Task.Delay(InteriorLoadDelayInMilliseconds);
            if (!player.IsComponentAlive)
            {
                return;
            }

            player.ToggleControllable(true);
            await _screenFadeService.FadeIn(player);
        }

        /// <summary>
        /// Leaving the property the door is in, then entering the one the destination is in. Moving within one property
        /// publishes nothing.
        /// </summary>
        private void PublishDoorEvents(Player player, ulong doorId, ulong? fromPropertyId, ulong? toPropertyId)
        {
            if (fromPropertyId == toPropertyId)
            {
                return;
            }
            if (fromPropertyId.HasValue)
            {
                _ = _serverEventAggregator.PublishAsync(new OnPropertyExitedEventArgs { Player = player, PropertyId = fromPropertyId.Value, DoorId = doorId });
            }
            if (toPropertyId.HasValue)
            {
                _ = _serverEventAggregator.PublishAsync(new OnPropertyEnteredEventArgs { Player = player, PropertyId = toPropertyId.Value, DoorId = doorId });
            }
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
