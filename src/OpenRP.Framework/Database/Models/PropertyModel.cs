using OpenRP.Framework.Database.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace OpenRP.Framework.Database.Models
{
    public class PropertyModel : BaseModel
    {
        public string Name { get; set; }
        // The jurisdiction the property lies in, where it would pay property tax; null for none.
        public ulong? JurisdictionId { get; set; }
        // Who owns the property: a character or a faction (a government is a faction), never both; null for nobody.
        public ulong? OwnerCharacterId { get; set; }
        public ulong? OwnerFactionId { get; set; }

        // Navigational Properties
        public List<PropertyDoorModel>? PropertyDoors { get; set; }
        public JurisdictionModel? Jurisdiction { get; set; }
        public CharacterModel? OwnerCharacter { get; set; }
        public FactionModel? OwnerFaction { get; set; }
    }
}
