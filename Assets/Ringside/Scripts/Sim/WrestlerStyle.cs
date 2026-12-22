using System.Collections.Generic;

namespace Ringside.Sim
{
    /// <summary>
    /// How a man fights: the moves he keeps going back to, how he strings them together, how fast it goes and how he ends it.
    /// Everything here is taste, so a style never makes anyone better: <see cref="Edge"/> evens out what the choice of moves
    /// would otherwise give or cost. The four types' styles are data in Balance.Styles.cs; a style editor only has to hand
    /// <see cref="For"/> another one.
    /// </summary>
    public sealed class WrestlerStyle
    {
        public string Name = "";
        /// <summary>By move name: how much more (or less) often he picks it than the tables in SequenceCatalog and MoveCatalog say,
        /// as an opener, a link, a counter or on its own. 1 = as listed there (so is a move that is not named), 0 = never.</summary>
        public Dictionary<string, double> Lean = new Dictionary<string, double>();
        /// <summary>By recipe id (SequenceCatalog.Recipes): how often he goes for that whole sequence. Not named = 1.</summary>
        public Dictionary<int, double> Recipes = new Dictionary<int, double>();
        /// <summary>How often he goes for a whole known sequence at all, compared to normal.</summary>
        public double Sequences = 1.0;
        /// <summary>How often he sets a move up (a hold, a whip, a gut kick) instead of just throwing it, compared to normal.</summary>
        public double SetUps = 1.0;
        /// <summary>How often he stays on a man he has put down, compared to normal.</summary>
        public double MatWork = 1.0;
        /// <summary>On screen: moves a minute while he is on top, compared to normal, and how long his big moves are left to sink in.</summary>
        public double Tempo = 1.0, Linger = 1.0;
        /// <summary>Chance that a man whose own finisher is a pin goes for a hold instead, once the body part he works is hurt enough.</summary>
        public double HoldFinish;
        /// <summary>Added to his chance to land a move, to keep win rates where they were (a stat-free correction, tuned with "MatchLogHarness styles").</summary>
        public double Edge;

        public double LeanOf(MoveDef move) => move != null && Lean.TryGetValue(move.Name, out double x) ? x : 1.0;
        public double RecipeWeight(int id) => Recipes.TryGetValue(id, out double x) ? x : 1.0;

        /// <summary>The style this man fights in. The one place that decides it.</summary>
        public static WrestlerStyle For(WrestlerSnapshot w) => For(w != null ? w.Archetype : Archetype.Showman);

        public static WrestlerStyle For(Archetype a) => Balance.Styles[(int)a];
    }
}
