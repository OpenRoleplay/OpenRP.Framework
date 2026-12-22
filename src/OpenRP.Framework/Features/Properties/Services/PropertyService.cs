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
        private const string NoDestinationError = "This door doesn't lead anywhere.";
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
            string? error = GetUseDoorError(player, destinationDoor);
            if (error != null)
            {
                player.SendPlayerInfoMessage(PlayerInfoMessageType.ERROR, error);
                return;
            }

            player.AddComponent<PropertyDoorTransition>();
            bool isCompleted = false;
            try
            {
                isCompleted = await MovePlayerThroughDoor(player, door, destinationDoor!);
            }
            finally
            {
                EndTransition(player, isCompleted);
            }
        }

        private static string? GetUseDoorError(Player player, PropertyDoor? destinationDoor)
        {
            if (player.InAnyVehicle)
                return "You can't use a door from inside a vehicle.";
            return destinationDoor == null ? NoDestinationError : null;
        }

        /// <summary>
        /// Freeze, fade out, move, let the interior load, unfreeze, fade in. False when it stopped on the way: the player
        /// left or died, or the destination was deleted.
        /// </summary>
        private async Task<bool> MovePlayerThroughDoor(Player player, PropertyDoor door, PropertyDoor destinationDoor)
        {
            // Read before the first await: the door can be deleted during the fade.
            ulong doorId = door.GetId();
            ulong? fromPropertyId = door.GetInsidePropertyId();

            player.ToggleControllable(false);
            await _screenFadeService.FadeOut(player);
            if (!IsAliveInGame(player))
            {
                return false;
            }
            if (!destinationDoor.IsComponentAlive || destinationDoor.IsDeleted())
            {
                player.SendPlayerInfoMessage(PlayerInfoMessageType.ERROR, NoDestinationError);
                return false;
            }

            ulong? toPropertyId = destinationDoor.GetInsidePropertyId();
            MovePlayerToDoor(player, destinationDoor);
            // Not awaited: a slow handler must not keep the player frozen behind a black screen. The dispatcher logs
            // handler errors.
            _ = PublishDoorEvents(player, doorId, fromPropertyId, toPropertyId);
            return await ShowInterior(player);
        }

        /// <summary>
        /// Gives the interior time to load, then unfreezes the player and fades in. False when they left or died meanwhile.
        /// </summary>
        private async Task<bool> ShowInterior(Player player)
        {
            await Task.Delay(InteriorLoadDelayInMilliseconds);
            if (!IsAliveInGame(player))
            {
                return false;
            }

            player.ToggleControllable(true);
            await _screenFadeService.FadeIn(player);
            return true;
        }

        /// <summary>
        /// Lets the player use doors again. A transition that stopped or failed halfway must not leave them frozen or
        /// looking at a black screen.
        /// </summary>
        private void EndTransition(Player player, bool isCompleted)
        {
            if (!player.IsComponentAlive)
            {
                return;
            }

            player.DestroyComponents<PropertyDoorTransition>();
            if (!isCompleted)
            {
                player.ToggleControllable(true);
                _screenFadeService.Clear(player);
            }
        }

        private static bool IsAliveInGame(Player player)
        {
            return player.IsComponentAlive && player.State != PlayerState.Wasted;
        }

        /// <summary>
        /// Leaving the property the door is in, then entering the one the destination is in. Moving within one property
        /// publishes nothing. A handler that fails is logged by the event dispatcher and doesn't stop the transition.
        /// </summary>
        private async Task PublishDoorEvents(Player player, ulong doorId, ulong? fromPropertyId, ulong? toPropertyId)
        {
            if (fromPropertyId == toPropertyId)
            {
                return;
            }
            if (fromPropertyId.HasValue)
            {
                await _serverEventAggregator.PublishAsync(new OnPropertyExitedEventArgs { Player = player, PropertyId = fromPropertyId.Value, DoorId = doorId });
            }
            if (toPropertyId.HasValue && player.IsComponentAlive)
            {
                await _serverEventAggregator.PublishAsync(new OnPropertyEnteredEventArgs { Player = player, PropertyId = toPropertyId.Value, DoorId = doorId });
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
