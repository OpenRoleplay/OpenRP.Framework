using Microsoft.Extensions.Logging;
using OpenRP.Framework.Features.Players.Extensions;
using OpenRP.Framework.Shared.Dialogs;
using OpenRP.Framework.Shared.Dialogs.Enums;
using OpenRP.Framework.Shared.Dialogs.Extensions;
using OpenRP.Framework.Shared.InteractionPoints.Components;
using OpenRP.Framework.Shared.InteractionPoints.Entities;
using OpenRP.Framework.Shared.ServerEvents.Entities.EventArgs;
using OpenRP.Framework.Shared.ServerEvents.Services;
using OpenRP.OpenMp.Streamer;
using SampSharp.Entities;
using SampSharp.Entities.SAMP;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Threading.Tasks;

namespace OpenRP.Framework.Shared.InteractionPoints.Services
{
    public class InteractionPointService : IInteractionPointService
    {
        // Points closer together than this share a spot: Y lets the player choose instead of guessing.
        private const float SameSpotDistance = 1.0f;

        private readonly IEntityManager _entityManager;
        private readonly IStreamerService _streamerService;
        private readonly IDialogService _dialogService;
        private readonly IServerEventAggregator _serverEventAggregator;
        private readonly IEnumerable<IInteractionKeyClaim> _keyClaims;
        private readonly ILogger<InteractionPointService> _logger;

        public InteractionPointService(IEntityManager entityManager, IStreamerService streamerService, IDialogService dialogService,
            IServerEventAggregator serverEventAggregator, IEnumerable<IInteractionKeyClaim> keyClaims, ILogger<InteractionPointService> logger)
        {
            _keyClaims = keyClaims;
            _entityManager = entityManager;
            _streamerService = streamerService;
            _dialogService = dialogService;
            _serverEventAggregator = serverEventAggregator;
            _logger = logger;
        }

        public InteractionPoint SetPoint(EntityId entity, InteractionPointOptions options)
        {
            RemovePoint(entity);
            InteractionPoint point = _entityManager.AddComponent<InteractionPoint>(entity, options);
            if (options.ShowLabel)
            {
                point.SetLabel(CreateLabel(entity, options));
            }
            if (options.MarkerModel.HasValue)
            {
                point.SetMarker(CreateMarker(entity, options, options.MarkerModel.Value));
            }
            return point;
        }

        public void RemovePoint(EntityId entity)
        {
            InteractionPoint? point = _entityManager.GetComponent<InteractionPoint>(entity);
            if (point != null)
            {
                _entityManager.Destroy(point);
            }
        }

        public IReadOnlyList<InteractionPoint> GetPointsInRange(Player player)
        {
            return _entityManager.GetComponents<InteractionPoint>()
                .Where(point => point.IsPlayerInRange(player))
                .OrderBy(point => point.GetDistanceTo(player))
                .ToList();
        }

        public T? GetNearest<T>(Player player) where T : Component
        {
            return GetPointsInRange(player)
                .Select(point => point.GetComponent<T>())
                .FirstOrDefault(component => component != null);
        }

        public void UseInteractionKey(Player player)
        {
            if (TryUseKeyClaim(player))
            {
                return;
            }

            InteractAtNearestPoint(player);
        }

        public void InteractAtNearestPoint(Player player)
        {
            if (!CanInteract(player))
            {
                return;
            }

            List<InteractionPoint> pointsOnSpot = GetPointsOnNearestSpot(player);
            if (pointsOnSpot.Count == 1)
            {
                _ = PublishInteraction(player, pointsOnSpot[0]);
            }
            else if (pointsOnSpot.Count > 1)
            {
                OpenPointChoice(player, pointsOnSpot);
            }
        }

        // Claims run before the vehicle check: a feature may need Y where points don't apply, such as fishing from a boat.
        private bool TryUseKeyClaim(Player player)
        {
            return _keyClaims.Any(claim => claim.TryUseInteractionKey(player));
        }

        private static bool CanInteract(Player player)
        {
            return !player.InAnyVehicle && player.IsPlayerPlayingAsCharacter();
        }

        private List<InteractionPoint> GetPointsOnNearestSpot(Player player)
        {
            IReadOnlyList<InteractionPoint> points = GetPointsInRange(player);
            if (points.Count == 0)
            {
                return new List<InteractionPoint>();
            }

            Vector3 nearestPosition = points[0].GetPosition();
            return points.Where(point => Vector3.Distance(point.GetPosition(), nearestPosition) <= SameSpotDistance).ToList();
        }

        private void OpenPointChoice(Player player, List<InteractionPoint> points)
        {
            BetterListDialog choiceDialog = new BetterListDialog("Use", "Cancel");
            choiceDialog.SetTitle(TitleType.Children, "What do you want to use?");
            Dictionary<int, InteractionPoint> pointsByRow = new Dictionary<int, InteractionPoint>();
            foreach (InteractionPoint point in points)
            {
                pointsByRow[choiceDialog.AddRow(point.GetPrompt())] = point;
            }

            _dialogService.ShowIgnoringDisconnect(player, choiceDialog, response =>
            {
                if (response.Response != DialogResponse.LeftButton || !pointsByRow.TryGetValue(response.ItemIndex, out InteractionPoint? point))
                {
                    return;
                }
                // The player may have walked away, or the point gone, while choosing.
                if (point.IsPlayerInRange(player))
                {
                    _ = PublishInteraction(player, point);
                }
            });
        }

        private async Task PublishInteraction(Player player, InteractionPoint point)
        {
            try
            {
                await _serverEventAggregator.PublishAsync(new OnPlayerInteractedEventArgs { Player = player, Point = point });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to publish an interaction at {Prompt}.", point.GetPrompt());
            }
        }

        private DynamicTextLabel CreateLabel(EntityId entity, InteractionPointOptions options)
        {
            return _streamerService.CreateDynamicTextLabel(options.GetLabelText(), options.LabelColor, options.Position + options.LabelOffset,
                options.LabelDrawDistance, testLos: options.LabelTestLos, virtualWorld: options.VirtualWorld, interior: options.Interior, parent: entity);
        }

        // ScriptedActionsOnlyEveryFewSeconds always shows. Nothing handles its pickup event, so walking in does nothing.
        private DynamicPickup CreateMarker(EntityId entity, InteractionPointOptions options, int markerModel)
        {
            return _streamerService.CreateDynamicPickup(markerModel, PickupType.ScriptedActionsOnlyEveryFewSeconds, options.Position,
                virtualWorld: options.VirtualWorld, interior: options.Interior, parent: entity);
        }
    }
}
