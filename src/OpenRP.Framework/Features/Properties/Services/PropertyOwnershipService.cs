using Microsoft.Extensions.DependencyInjection;
using OpenRP.Framework.Features.Characters.Components;
using OpenRP.Framework.Features.Characters.Services;
using OpenRP.Framework.Features.Factions.Components;
using OpenRP.Framework.Features.Factions.Entities;
using OpenRP.Framework.Features.Factions.Services;
using OpenRP.Framework.Features.Players.Extensions;
using OpenRP.Framework.Features.Properties.Components;
using SampSharp.Entities.SAMP;
using System.Collections.Generic;
using System.Linq;

namespace OpenRP.Framework.Features.Properties.Services
{
    public class PropertyOwnershipService : IPropertyOwnershipService
    {
        private const string NobodyName = "Nobody";

        private readonly IFactionService _factionService;
        private readonly IFactionMembershipService _factionMembershipService;
        private readonly IPropertyEditorService _propertyEditorService;
        private readonly IServiceScopeFactory _scopeFactory;

        public PropertyOwnershipService(IFactionService factionService, IFactionMembershipService factionMembershipService, IPropertyEditorService propertyEditorService,
            IServiceScopeFactory scopeFactory)
        {
            _factionService = factionService;
            _factionMembershipService = factionMembershipService;
            _propertyEditorService = propertyEditorService;
            _scopeFactory = scopeFactory;
        }

        public bool IsPlayerPropertyManager(Player player, Property property)
        {
            if (!player.IsPlayerPlayingAsCharacter())
            {
                return false;
            }

            return IsCharacterPropertyManager(player.GetPlayerCurrentlyPlayingAsCharacter(), property);
        }

        public bool IsCharacterPropertyManager(Character character, Property property)
        {
            if (property.GetOwnerCharacterId() == character.GetId())
            {
                return true;
            }
            return IsManagingMemberOfOwningFaction(character, property);
        }

        public List<Property> GetPropertiesManagedBy(Character character)
        {
            return _propertyEditorService.GetProperties()
                .Where(property => IsCharacterPropertyManager(character, property))
                .OrderBy(property => property.GetName())
                .ToList();
        }

        public string GetOwnerName(Property property)
        {
            ulong? ownerFactionId = property.GetOwnerFactionId();
            if (ownerFactionId.HasValue)
            {
                return _factionService.GetFaction(ownerFactionId.Value)?.GetName() ?? $"Faction #{ownerFactionId.Value}";
            }

            ulong? ownerCharacterId = property.GetOwnerCharacterId();
            return ownerCharacterId.HasValue ? GetCharacterName(ownerCharacterId.Value) : NobodyName;
        }

        private bool IsManagingMemberOfOwningFaction(Character character, Property property)
        {
            ulong? ownerFactionId = property.GetOwnerFactionId();
            Faction? faction = ownerFactionId.HasValue ? _factionService.GetFaction(ownerFactionId.Value) : null;
            if (faction == null)
            {
                return false;
            }
            // The leader runs the faction's properties even when no rank has faction.properties, as with its accounts.
            return _factionMembershipService.IsLeader(character, faction)
                || _factionMembershipService.HasFactionPermission(character, faction, FactionPermissions.Properties);
        }

        // ICharacterService holds a database context, so it's taken from a scope that only lives for this lookup.
        private string GetCharacterName(ulong characterId)
        {
            using IServiceScope scope = _scopeFactory.CreateScope();
            ICharacterService characterService = scope.ServiceProvider.GetRequiredService<ICharacterService>();
            return characterService.GetCharacterNames(new[] { characterId }).TryGetValue(characterId, out string? name)
                ? name
                : $"Character #{characterId}";
        }
    }
}
