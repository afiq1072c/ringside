// What the player's wrestler goes for when ahead, when hurt and late in the match: set between matches, never
// during one. Like a style it is taste (which moves he reaches for), so no pick is meant to win more.
//
// Part of Ringside.Core (noEngineReferences = true): never reference UnityEngine.

using System.Collections.Generic;

namespace Ringside.Sim
{
    public enum Situation { Ahead = 0, Hurt = 1, Late = 2 }

    public sealed class Habit
    {
        public string Name = "";
        /// <summary>One line on what the player will see.</summary>
        public string Sight = "";
        /// <summary>By move name: how much more often he picks it while the situation holds. Not named = BigMoves or 1.</summary>
        public Dictionary<string, double> Lean = new Dictionary<string, double>();
        /// <summary>Extra lean on every big move (Value 5 and up) not named in Lean.</summary>
        public double BigMoves = 1.0;
        /// <summary>Added chance that a pin finisher becomes a hold on a hurt body part.</summary>
        public double HoldFinish;

        public double LeanOf(MoveDef m) => m == null ? 1.0 : Lean.TryGetValue(m.Name, out double x) ? x : m.IsBig ? BigMoves : 1.0;
    }

    public static class Habits
    {
        static Dictionary<string, double> Moves(double x, params string[] names)
        {
            var d = new Dictionary<string, double>();
            foreach (var n in names) d[n] = x;
            return d;
        }

        /// <summary>By Situation, then by choice. Choice 0 is always "his own way" (no change).</summary>
        public static readonly Habit[][] Options =
        {
            new[]
            {
                new Habit { Name = "His own way", Sight = "Fights as his style does." },
                new Habit { Name = "Show off", Sight = "Plays to the crowd while he is on top.", Lean = Moves(5.0, "Taunt", "Corner Chops") },
                new Habit { Name = "Keep them down", Sight = "Stomps and works the mat.", Lean = Moves(3.0, "Stomp", "Elbow Drop", "Headlock Takeover", "Side Headlock") },
                new Habit { Name = "Go for the kill", Sight = "Throws the big moves early and often.", BigMoves = 1.9 },
            },
            new[]
            {
                new Habit { Name = "His own way", Sight = "Fights as his style does." },
                new Habit { Name = "Slug it out", Sight = "Comes back swinging.", Lean = Moves(2.8, "Punch", "Forearm", "Kick", "Corner Chops") },
                new Habit { Name = "Tie them up", Sight = "Grabs a hold to slow things down.", Lean = Moves(2.8, "Grapple", "Wristlock", "Side Headlock", "Headlock Takeover", "Waistlock", "Arm Wringer") },
                new Habit { Name = "Gamble", Sight = "Risks a big move to turn it around.", BigMoves = 2.0 },
            },
            new[]
            {
                new Habit { Name = "His own way", Sight = "Fights as his style does." },
                new Habit { Name = "Bring the big ones", Sight = "Slams, dives and bombs down the stretch.", BigMoves = 1.9 },
                new Habit { Name = "Look for the hold", Sight = "Works a limb and may end it by submission.", HoldFinish = 0.45,
                            Lean = Moves(2.0, "Wristlock", "Arm Wringer", "Drop Toe Hold", "Side Headlock", "Headlock Takeover") },
                new Habit { Name = "Feed off the crowd", Sight = "Calls on the people before the finish.", Lean = Moves(8.0, "Taunt") },
            },
        };

        /// <summary>The choice in force for a situation; anything out of range counts as "his own way".</summary>
        public static Habit Of(int[] picks, Situation s)
        {
            int i = picks != null && (int)s < picks.Length ? picks[(int)s] : 0;
            var set = Options[(int)s];
            return set[i > 0 && i < set.Length ? i : 0];
        }
    }
}
