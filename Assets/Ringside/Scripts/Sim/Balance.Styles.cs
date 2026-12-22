// Balance.Styles.cs: how each wrestler type fights (WrestlerStyle). Pure data: change a number, run
// "MatchLogHarness styles" to see how different the types look and that nobody wins more than before.
//
//   Powerhouse  few, heavy moves: shoulder blocks, slams, the corner, boots on a downed man.
//   Technician  holds and takedowns: wristlocks, waistlocks, suplexes, always on the mat.
//   High-Flyer  quick and off the ropes: arm drags, headscissors, dropkicks, moonsaults.
//   Showman     punches, chops and showing off: every second thing he does is for the crowd.
//
// Part of Ringside.Core (noEngineReferences = true): never reference UnityEngine.

using System.Collections.Generic;
using Ringside.Sim;

namespace Ringside
{
    public static partial class Balance
    {
        /// <summary>In Archetype order: Powerhouse, Technician, HighFlyer, Showman.</summary>
        public static readonly WrestlerStyle[] Styles =
        {
            new WrestlerStyle
            {
                Name = "Powerhouse", Tempo = 0.80, Linger = 1.25, SetUps = 0.75, MatWork = 1.5, Sequences = 0.7, HoldFinish = 0.12, Edge = -0.008,
                Lean = new Dictionary<string, double>
                {
                    ["Shoulder Block"] = 3.0, ["Slam"] = 2.0, ["Spinebuster"] = 2.0, ["Back Body Drop"] = 1.8, ["Clothesline"] = 1.5, ["Lariat"] = 1.5,
                    ["Corner Splash"] = 2.0, ["Corner Whip"] = 1.4, ["Back Suplex"] = 2.0, ["Big Boot"] = 2.5, ["Push Off"] = 2.0, ["Stomp"] = 1.6, ["Superplex"] = 1.5,
                    ["Irish Whip"] = 0.55, ["Side Headlock"] = 0.9, ["Forearm"] = 1.1, ["Elbow Drop"] = 0.9, ["German Suplex"] = 0.8,
                    ["Waistlock"] = 0.3, ["Gut Kick"] = 0.5, ["DDT"] = 0.3, ["Kick"] = 0.3, ["Headlock Takeover"] = 0.4, ["Snapmare"] = 0.3, ["Duck"] = 0.4, ["Taunt"] = 0.8,
                    ["Wristlock"] = 0.2, ["Arm Wringer"] = 0.3, ["Hip Toss"] = 0.3, ["Arm Drag"] = 0.05, ["Dropkick"] = 0.05, ["Leapfrog"] = 0.05, ["Drop-Down"] = 0.05,
                    ["Drop Toe Hold"] = 0.05, ["Headscissors"] = 0, ["Moonsault"] = 0, ["Superkick"] = 0, ["Cutter"] = 0, ["Sidestep"] = 0.5,
                },
                Recipes = new Dictionary<int, double> { [1] = 0.2, [4] = 0, [5] = 0.3, [6] = 1.0, [7] = 2.0, [8] = 0.1, [9] = 2.0, [10] = 0.4, [2] = 0.3, [3] = 0.2, [11] = 1.0, [12] = 0.3 },
            },
            new WrestlerStyle
            {
                Name = "Technician", Tempo = 0.95, Linger = 1.0, SetUps = 1.1, MatWork = 1.0, Sequences = 1.2, HoldFinish = 0.40, Edge = -0.024,
                Lean = new Dictionary<string, double>
                {
                    ["Wristlock"] = 2.2, ["Arm Wringer"] = 2.5, ["Waistlock"] = 1.0, ["Headlock Takeover"] = 2.5, ["Drop Toe Hold"] = 2.2, ["Grapple"] = 2.0,
                    ["German Suplex"] = 1.5, ["Snapmare"] = 1.6, ["Slam"] = 1.1, ["Back Suplex"] = 1.5, ["Side Headlock"] = 1.1, ["Elbow Drop"] = 0.8,
                    ["Irish Whip"] = 0.25, ["Corner Whip"] = 0.15, ["Gut Kick"] = 0.5, ["DDT"] = 0.7, ["Kick"] = 0.7, ["Arm Drag"] = 0.8, ["Hip Toss"] = 0.6,
                    ["Clothesline"] = 0.2, ["Lariat"] = 0.15, ["Punch"] = 0.25, ["Stomp"] = 0.3, ["Shoulder Block"] = 0.1, ["Corner Chops"] = 0.3, ["Corner Splash"] = 0.3,
                    ["Dropkick"] = 0.3, ["Leapfrog"] = 0.3, ["Drop-Down"] = 0.5, ["Taunt"] = 0.15, ["Moonsault"] = 0, ["Spinebuster"] = 0.2, ["Back Body Drop"] = 0.5,
                    ["Big Boot"] = 0.1, ["Superkick"] = 0.3, ["Headscissors"] = 0.4, ["Cutter"] = 0.3, ["Forearm"] = 0.7,
                },
                Recipes = new Dictionary<int, double> { [1] = 0.8, [4] = 0.1, [5] = 0.5, [6] = 1.5, [7] = 0.1, [8] = 2.0, [9] = 0.4, [10] = 1.5, [2] = 0.4, [3] = 2.5, [11] = 1.0, [12] = 0.2 },
            },
            new WrestlerStyle
            {
                Name = "High-Flyer", Tempo = 1.25, Linger = 0.85, SetUps = 0.6, MatWork = 0.7, Sequences = 1.1, HoldFinish = 0.05, Edge = -0.026,
                Lean = new Dictionary<string, double>
                {
                    ["Arm Drag"] = 2.0, ["Headscissors"] = 3.0, ["Dropkick"] = 2.2, ["Moonsault"] = 2.5, ["Leapfrog"] = 1.6, ["Drop-Down"] = 1.3, ["Hip Toss"] = 1.0,
                    ["Kick"] = 1.4, ["Cutter"] = 2.5, ["Superkick"] = 1.5, ["Sidestep"] = 1.5, ["Duck"] = 1.2,
                    ["Irish Whip"] = 0.45, ["Corner Whip"] = 0.4, ["Gut Kick"] = 0.25, ["DDT"] = 0.8, ["Snapmare"] = 0.7, ["Wristlock"] = 0.4, ["Arm Wringer"] = 0.3,
                    ["Side Headlock"] = 0.3, ["Headlock Takeover"] = 0.3, ["Waistlock"] = 0.1, ["German Suplex"] = 0.1, ["Slam"] = 0.2, ["Clothesline"] = 0.15, ["Lariat"] = 0.05,
                    ["Punch"] = 0.3, ["Stomp"] = 0.15, ["Elbow Drop"] = 0.2, ["Corner Chops"] = 0.4, ["Shoulder Block"] = 0, ["Spinebuster"] = 0, ["Back Body Drop"] = 0.2,
                    ["Grapple"] = 0.3, ["Taunt"] = 0.8, ["Forearm"] = 0.6, ["Drop Toe Hold"] = 0.4, ["Push Off"] = 0.6, ["Big Boot"] = 0,
                },
                Recipes = new Dictionary<int, double> { [1] = 0.1, [4] = 2.0, [5] = 0.6, [6] = 0.2, [7] = 0.2, [8] = 0.2, [9] = 0.3, [10] = 0.2, [2] = 2.0, [3] = 0.3, [11] = 0.1, [12] = 2.0 },
            },
            new WrestlerStyle
            {
                Name = "Showman", Tempo = 1.0, Linger = 1.0, SetUps = 0.9, MatWork = 1.2, Sequences = 0.8, HoldFinish = 0.08, Edge = 0.009,
                Lean = new Dictionary<string, double>
                {
                    ["Taunt"] = 2.4, ["Punch"] = 1.8, ["Corner Chops"] = 2.2, ["Corner Whip"] = 1.6, ["DDT"] = 1.8, ["Superkick"] = 2.0, ["Elbow Drop"] = 1.8, ["Gut Kick"] = 1.3,
                    ["Clothesline"] = 1.0, ["Kick"] = 0.9, ["Side Headlock"] = 1.2, ["Hip Toss"] = 0.8, ["Corner Splash"] = 0.8,
                    ["Irish Whip"] = 0.5, ["Lariat"] = 0.6, ["Forearm"] = 0.8, ["Stomp"] = 0.6, ["Shoulder Block"] = 0.3, ["Dropkick"] = 0.4, ["Slam"] = 0.4,
                    ["Waistlock"] = 0.1, ["German Suplex"] = 0, ["Wristlock"] = 0.2, ["Arm Wringer"] = 0.3, ["Arm Drag"] = 0.3, ["Headlock Takeover"] = 0.3, ["Snapmare"] = 0.8,
                    ["Leapfrog"] = 0.4, ["Drop-Down"] = 0.4, ["Headscissors"] = 0.2, ["Moonsault"] = 0, ["Spinebuster"] = 0.2, ["Back Body Drop"] = 0.8, ["Grapple"] = 0.5, ["Drop Toe Hold"] = 0.3,
                },
                Recipes = new Dictionary<int, double> { [1] = 0.3, [4] = 0.1, [5] = 2.5, [6] = 0.8, [7] = 2.5, [8] = 0.2, [9] = 0.8, [10] = 0.1, [2] = 0.6, [3] = 0.1, [11] = 0.6, [12] = 0.6 },
            },
        };

        // =====================================================================
        // WINS THAT DON'T NEED THE FINISHER (still only pins and submissions)
        // =====================================================================
        /// <summary>
        /// Chance that a cover after a big move late in the match is the one that gets the three. Before this only a finisher could
        /// win, so no other near-fall was ever a real threat. By MatchBilling (Opener, Standard, MainEvent): a title is nearly
        /// always won with the finisher. Falls under the same rules as a finisher: after the tease, straight out of a turn, never early.
        /// </summary>
        public static readonly double[] SurprisePinChance = { 0.45, 0.45, 0.10 };
        /// <summary>Finish payoff of a surprise pin (a finisher gives FinishFinisherBonus).</summary>
        public const double FinishSurpriseBonus = 0.3;
    }
}
