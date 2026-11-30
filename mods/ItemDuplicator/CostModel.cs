using System;

namespace ItemDuplicator
{
    /// <summary>
    /// Pure cost formula, no game dependencies.
    /// Up to `threshold` the cost is simply factor * value (default: 2x the value).
    /// Above it the cost keeps that curve's value at the threshold and then scales as (value / threshold)^exponent,
    /// so the two parts meet without a jump: cost = factor * threshold * (value / threshold)^exponent.
    /// </summary>
    public static class CostModel
    {
        public static double Compute(double itemValue, double factor, double threshold, double exponent)
        {
            if (itemValue < 0) itemValue = 0;
            if (threshold < 1) threshold = 1;
            double cost = itemValue <= threshold
                ? factor * itemValue
                : factor * threshold * Math.Pow(itemValue / threshold, exponent);
            return double.IsNaN(cost) ? double.MaxValue : cost;
        }

        /// <summary>Whole energy units (the game's energy is an int), at least 1, rounded up.</summary>
        public static int ToEnergy(double cost)
        {
            double c = Math.Ceiling(cost);
            if (c < 1) return 1;
            if (c > int.MaxValue) return int.MaxValue;
            return (int)c;
        }
    }
}
