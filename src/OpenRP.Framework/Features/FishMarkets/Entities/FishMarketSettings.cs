namespace OpenRP.Framework.Features.FishMarkets.Entities
{
    public static class FishMarketSettings
    {
        // Every fish market's storage holds 500 kg of fish.
        public const uint StorageMaxWeightInGrams = 500000;

        // A dialog can only hold so much text, so long fish lists are cut off.
        public const int MaxFishDialogRows = 50;

        // The $ pickup, only a marker: walking into it does nothing.
        public const int SellPointMarkerModel = 1274;

        public const float DefaultSellPointRange = 3.0f;
        public const float MaxSellPointRange = 20.0f;

        public const string SellCommand = "/sellfish";
        public const string SellPointPrompt = "Fish market";

        public const int SyncIntervalInMilliseconds = 60000;
    }
}
