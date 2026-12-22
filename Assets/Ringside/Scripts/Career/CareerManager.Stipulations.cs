using Ringside.Sim;

namespace Ringside.Career
{
    /// <summary>
    /// Which big matches get special rules. Booked offers carry the rule so the player sees it before accepting;
    /// title defences decide on the night. Tunables: Balance.Bookings.cs.
    /// </summary>
    public sealed partial class CareerManager
    {
        /// <summary>A two-out-of-three-falls roll on its own RNG stream (the other career rolls stay as they were).</summary>
        MatchStipulation RollStipulation(int tier, double chance, int salt) =>
            tier >= Balance.TwoFallsMinTier && CareerRng.For(_s.Seed, _s.Week, CareerRng.StreamMatch, salt).NextDouble() < chance
                ? MatchStipulation.TwoOutOfThreeFalls : MatchStipulation.Standard;

        static void SetStipulation(PendingMatch pm, MatchStipulation rule) => pm.Config.Stipulation = rule;
    }
}
