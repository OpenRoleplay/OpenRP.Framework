using System.Globalization;

namespace OpenRP.Framework.Shared.Weights.Helpers
{
    /// <summary>
    /// Weights in grams written the way players read them. Shared by fishing and fish markets.
    /// </summary>
    public static class WeightText
    {
        private const uint GramsPerKilogram = 1000;

        /// <summary>
        /// The weight as players read it, for example "850 g" or "12.4 kg".
        /// </summary>
        public static string GetWeightText(uint weightInGrams)
        {
            if (weightInGrams < GramsPerKilogram)
            {
                return $"{weightInGrams} g";
            }

            double weightInKilograms = weightInGrams / (double)GramsPerKilogram;
            return $"{weightInKilograms.ToString("0.#", CultureInfo.InvariantCulture)} kg";
        }
    }
}
