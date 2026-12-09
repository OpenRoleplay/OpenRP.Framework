using Microsoft.Extensions.Logging;
using OpenRP.Framework.Features.Harvestables.Components;
using OpenRP.Framework.Features.Harvestables.Entities;
using OpenRP.Framework.Shared.Chat.Enums;
using OpenRP.Framework.Shared.Chat.Extensions;
using OpenRP.Framework.Shared.InteractionPoints.Components;
using OpenRP.Framework.Shared.InteractionPoints.Entities;
using OpenRP.Framework.Shared.InteractionPoints.Services;
using OpenRP.Framework.Shared.ServerEvents.Entities.EventArgs;
using OpenRP.Framework.Shared.ServerEvents.Services;
using OpenRP.OpenMp.Streamer;
using SampSharp.Entities;
using SampSharp.Entities.SAMP;
using System;
using System.Collections.Generic;
using System.Linq;

namespace OpenRP.Framework.Features.Harvestables.Services
{
    public class HarvestableService : IHarvestableService
    {
        private const float LabelHeightAbovePlant = 0.25f;
        private const float LabelDrawDistance = 1.5f;
        private const float HarvestRange = 3.0f;

        private readonly IEntityManager _entityManager;
        private readonly IStreamerService _streamerService;
        private readonly IInteractionPointService _interactionPointService;
        private readonly IServerEventAggregator _serverEventAggregator;
        private readonly List<IHarvestableModel> _harvestableModels;
        private readonly ILogger<HarvestableService> _logger;

        public HarvestableService(IEntityManager entityManager, IStreamerService streamerService, IInteractionPointService interactionPointService,
            IServerEventAggregator serverEventAggregator, IEnumerable<IHarvestableModel> harvestableModels, ILogger<HarvestableService> logger)
        {
            _interactionPointService = interactionPointService;
            _entityManager = entityManager;
            _streamerService = streamerService;
            _serverEventAggregator = serverEventAggregator;
            _harvestableModels = harvestableModels.ToList();
            _logger = logger;
            LogDuplicateModels();
        }

        public bool IsHarvestableModel(int modelId)
        {
            return GetModelByObjectModelId(modelId) != null;
        }

        public IEnumerable<string> GetResourceNames()
        {
            return _harvestableModels.Select(model => model.ResourceName);
        }

        public bool AddHarvestable(EntityId entityId, int modelId, Vector3 position, int interior, int virtualWorld)
        {
            IHarvestableModel? harvestableModel = GetModelByObjectModelId(modelId);
            if (harvestableModel == null)
            {
                return false;
            }

            Vector3 labelPosition = new Vector3(position.XY, position.Z + LabelHeightAbovePlant);
            HarvestablePlant plant = harvestableModel.AddPlant(entityId, labelPosition);
            SetPlantPoint(entityId, plant, interior, virtualWorld);
            return true;
        }

        public void RemoveHarvestable(EntityId entityId)
        {
            _interactionPointService.RemovePoint(entityId);
            foreach (HarvestablePlant plant in GetPlantsOnEntity(entityId))
            {
                plant.Destroy();
            }
        }

        public bool CreateHarvestable(int modelId, Vector3 position, Vector3 rotation)
        {
            if (!IsHarvestableModel(modelId))
            {
                return false;
            }

            EntityId entityId = HarvestableEntities.GenerateHarvestablePlantId();
            _streamerService.CreateDynamicObject(modelId, position, rotation, parent: entityId);
            return AddHarvestable(entityId, modelId, position, InteractionPointOptions.AnySpace, InteractionPointOptions.AnySpace);
        }

        public void BeginHarvest(Player player, string resourceName)
        {
            IHarvestableModel? harvestableModel = GetModelByResourceName(resourceName);
            HarvestablePlant? plant = harvestableModel == null ? null : GetNearbyPlant(harvestableModel, player);
            BeginHarvest(player, resourceName, harvestableModel, plant);
        }

        public void BeginHarvestAt(Player player, InteractionPoint point)
        {
            foreach (IHarvestableModel harvestableModel in _harvestableModels)
            {
                HarvestablePlant? plant = harvestableModel.GetPlants().FirstOrDefault(plant => plant.Entity == point.Entity);
                if (plant != null)
                {
                    BeginHarvest(player, harvestableModel.ResourceName, harvestableModel, plant);
                    return;
                }
            }
        }

        private void BeginHarvest(Player player, string resourceName, IHarvestableModel? harvestableModel, HarvestablePlant? plant)
        {
            string? error = GetBeginHarvestError(player, resourceName, harvestableModel, plant);
            if (error != null)
            {
                player.SendPlayerInfoMessage(PlayerInfoMessageType.ERROR, error);
                return;
            }

            player.AddComponent<PlayerHarvesting>(plant!, harvestableModel!);
            player.ApplyAnimation(harvestableModel!.HarvestAnimationLibrary, harvestableModel.HarvestAnimationName, 4.1f, true, false, false, true, 0);
            player.SendPlayerInfoMessage(PlayerInfoMessageType.INFO, $"You are now harvesting {harvestableModel.ResourceName}.");
        }

        public void EndFinishedHarvests()
        {
            foreach (PlayerHarvesting harvesting in _entityManager.GetComponents<PlayerHarvesting>().Where(harvesting => harvesting.IsFinished()).ToList())
            {
                EndHarvest(harvesting);
            }
        }

        private static string? GetBeginHarvestError(Player player, string resourceName, IHarvestableModel? harvestableModel, HarvestablePlant? plant)
        {
            if (harvestableModel == null)
                return $"No harvestable resource found for '{resourceName}'.";
            if (player.GetComponent<PlayerHarvesting>() != null)
                return "You are already harvesting something!";
            if (plant == null)
                return $"You are not near any harvestable {harvestableModel.ResourceName}!";
            if (!plant.HasHarvestsLeft())
                return "This plant has nothing left to harvest.";
            return null;
        }

        private void EndHarvest(PlayerHarvesting harvesting)
        {
            Player player = harvesting.GetComponent<Player>();
            HarvestablePlant plant = harvesting.GetPlant();
            string resourceName = harvesting.GetHarvestableModel().ResourceName;
            harvesting.Destroy();
            player.ClearAnimations();

            // The plant's component is destroyed when its object despawned or was moved during the harvest.
            if (!plant.IsComponentAlive || !plant.HasHarvestsLeft())
            {
                player.SendPlayerInfoMessage(PlayerInfoMessageType.ERROR, "There was nothing left to harvest.");
                return;
            }

            plant.RemoveOneHarvest();
            player.SendPlayerInfoMessage(PlayerInfoMessageType.INFO, $"You have harvested 1x {resourceName}.");
            PublishResourceHarvested(player, resourceName);
        }

        private async void PublishResourceHarvested(Player player, string resourceName)
        {
            try
            {
                await _serverEventAggregator.PublishAsync(new OnResourceHarvestedEventArgs { Player = player, ResourceName = resourceName });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to publish that {ResourceName} was harvested.", resourceName);
            }
        }

        private IHarvestableModel? GetModelByObjectModelId(int modelId)
        {
            return _harvestableModels.FirstOrDefault(model => model.ResourceObjectModelIds.Contains(modelId));
        }

        private IHarvestableModel? GetModelByResourceName(string resourceName)
        {
            return _harvestableModels.FirstOrDefault(model => model.ResourceName.Equals(resourceName, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// The nearest plant of this model the player stands at.
        /// </summary>
        private HarvestablePlant? GetNearbyPlant(IHarvestableModel harvestableModel, Player player)
        {
            List<HarvestablePlant> plants = harvestableModel.GetPlants().ToList();
            return _interactionPointService.GetPointsInRange(player)
                .Select(point => plants.FirstOrDefault(plant => plant.Entity == point.Entity))
                .FirstOrDefault(plant => plant != null);
        }

        /// <summary>
        /// The plant's point is in its map object's interior and virtual world, so it can only be harvested (and seen)
        /// there.
        /// </summary>
        private void SetPlantPoint(EntityId entityId, HarvestablePlant plant, int interior, int virtualWorld)
        {
            _interactionPointService.SetPoint(entityId, new InteractionPointOptions
            {
                Position = plant.GetLabelPosition(),
                Interior = interior,
                VirtualWorld = virtualWorld,
                Range = HarvestRange,
                Prompt = $"Harvest {plant.GetResourceName()}",
                CommandHint = $"/harvest {plant.GetResourceName()}",
                LabelText = plant.GetLabelText(),
                LabelDrawDistance = LabelDrawDistance,
                LabelTestLos = true,
            });
        }

        private List<HarvestablePlant> GetPlantsOnEntity(EntityId entityId)
        {
            return _harvestableModels.SelectMany(model => model.GetPlants()).Where(plant => plant.Entity == entityId).ToList();
        }

        /// <summary>
        /// Two plant types with the same name or object model would shadow each other, so that's reported at startup.
        /// </summary>
        private void LogDuplicateModels()
        {
            foreach (string resourceName in _harvestableModels.GroupBy(model => model.ResourceName.ToLowerInvariant()).Where(group => group.Count() > 1).Select(group => group.Key))
            {
                _logger.LogError("Several harvestable models use the resource name '{ResourceName}'.", resourceName);
            }

            foreach (int modelId in _harvestableModels.SelectMany(model => model.ResourceObjectModelIds).GroupBy(id => id).Where(group => group.Count() > 1).Select(group => group.Key))
            {
                _logger.LogError("Several harvestable models use object model {ModelId}.", modelId);
            }
        }
    }
}
