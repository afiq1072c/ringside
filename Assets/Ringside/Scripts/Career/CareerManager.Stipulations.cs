using Ringside.Sim;

namespace Ringside.Career
{
    /// <summary>
    /// Which big matches get special rules. Booked offers carry the rule so the player sees it before accepting;
    /// title defences and backyard revenge matches decide on the night. Tunables: Balance.Bookings.cs.
    /// </summary>
    public sealed partial class CareerManager
    {
        // Each roll has its own RNG stream, so the other career rolls stay as they were.
        double RuleRoll(int salt) => CareerRng.For(_s.Seed, _s.Week, CareerRng.StreamMatch, salt).NextDouble();

        MatchStipulation TitleRules(int tier, double ironMan, double twoFalls, int salt)
        {
            double roll = RuleRoll(salt);
            if (tier >= Balance.IronManMinTier && roll < ironMan) return MatchStipulation.IronMan;
            if (tier >= Balance.TwoFallsMinTier && roll >= ironMan && roll < ironMan + twoFalls) return MatchStipulation.TwoOutOfThreeFalls;
            return MatchStipulation.Standard;
        }

        MatchStipulation GrudgeRules(int tier, int salt)
        {
            double roll = RuleRoll(salt);
            if (roll < Balance.HardcoreGrudgeChance) return MatchStipulation.Hardcore;
            if (tier >= Balance.TwoFallsMinTier && roll < Balance.HardcoreGrudgeChance + Balance.TwoFallsGrudgeChance) return MatchStipulation.TwoOutOfThreeFalls;
            return MatchStipulation.Standard;
        }

        static void SetStipulation(PendingMatch pm, MatchStipulation rule) => pm.Config.Stipulation = rule;
    }
}
