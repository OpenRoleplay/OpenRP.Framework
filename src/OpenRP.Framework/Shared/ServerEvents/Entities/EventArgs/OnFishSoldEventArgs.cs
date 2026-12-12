using OpenRP.Framework.Features.FishMarkets.Components;
using SampSharp.Entities.SAMP;

namespace OpenRP.Framework.Shared.ServerEvents.Entities.EventArgs
{
    /// <summary>
    /// A player sold fish to a fish market: the fish are in its storage and the player was paid in cash.
    /// </summary>
    public class OnFishSoldEventArgs : ServerEventArgs
    {
        public required Player Player { get; init; }
        public required FishMarket Market { get; init; }
        public required int FishCount { get; init; }
        public required uint TotalWeightInGrams { get; init; }
        public required decimal Amount { get; init; }
        public required ulong CurrencyId { get; init; }
    }
}
