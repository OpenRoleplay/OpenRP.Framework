using OpenRP.Framework.Database.Entities;

namespace OpenRP.Framework.Database.Models
{
    /// <summary>
    /// A spot where players sell fish to a fish market, placed in game by an admin.
    /// </summary>
    public class FishSellPointModel : BaseModel
    {
        public ulong FishMarketId { get; set; }
        public float X { get; set; }
        public float Y { get; set; }
        public float Z { get; set; }
        public int Interior { get; set; }
        // The property whose virtual world the point is in (inside the shop); null for outside, in the shared world.
        public ulong? InsidePropertyId { get; set; }
        // How near a player has to be to sell here.
        public float Range { get; set; }

        // Navigational Properties
        public FishMarketModel? FishMarket { get; set; }
        public PropertyModel? InsideProperty { get; set; }
    }
}
