using System;

namespace Ringside.Sim
{
    /// <summary>
    /// THE crowd intensity formula. One channel, four consumers (audio, Match Quality, visuals,
    /// commentary). Only the simulator calls Compute(); every consumer reads the emitted value
    /// (OnCrowdIntensity / MatchResult.CrowdSeries). Never recompute crowd anywhere else.
    ///
    /// crowd = baseCrowd(tier) * (0.4 + 0.3*volatility + 0.2*nearFallProximity + 0.1*rivalryHeat) * tierMultiplier
    /// </summary>
    public static class CrowdIntensityModel
    {
        /// <param name="volatility">0..1 recent momentum volatility</param>
        /// <param name="nearFallProximity">0..1, 1 inside a near-fall window, fading after</param>
        /// <param name="rivalryHeat">0..1 rivalry meter / 100</param>
        public static double Compute(int tier, double volatility, double nearFallProximity, double rivalryHeat)
        {
            double mix = Balance.CrowdWeightBase
                       + Balance.CrowdWeightVolatility * Clamp01(volatility)
                       + Balance.CrowdWeightNearFall * Clamp01(nearFallProximity)
                       + Balance.CrowdWeightRivalry * Clamp01(rivalryHeat);
            double v = Balance.BaseCrowd[tier] * mix * Balance.CrowdTierMultiplier[tier];
            return Math.Max(0, Math.Min(100, v));
        }

        static double Clamp01(double x) => x < 0 ? 0 : x > 1 ? 1 : x;
    }
}
