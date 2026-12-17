using OpenRP.Framework.Features.Commands.Attributes;
using OpenRP.Framework.Features.Properties.Services;
using SampSharp.Entities;
using SampSharp.Entities.SAMP;

using System.Threading.Tasks;

namespace OpenRP.Framework.Features.Properties.Commands
{
    public class EnterCommand : ISystem
    {
        [ServerCommand(PermissionGroups = new string[] { "Default" },
            Description = "Go through the property door you're standing at.",
            CommandGroups = new string[] { "Properties" })]
        public Task Enter(Player player, IPropertyService propertyService)
        {
            return propertyService.UseNearbyDoor(player);
        }

        [ServerCommand(PermissionGroups = new string[] { "Default" },
            Description = "Go through the property door you're standing at.",
            CommandGroups = new string[] { "Properties" })]
        public Task Exit(Player player, IPropertyService propertyService)
        {
            return propertyService.UseNearbyDoor(player);
        }
    }
}
