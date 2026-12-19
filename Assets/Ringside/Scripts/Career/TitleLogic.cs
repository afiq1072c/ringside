using System;
using Ringside.World;

namespace Ringside.Career
{
    public enum DefenseOutcome { Great, Solid, Weak }

    /// <summary>Title reign prestige rules: start 50, +5 per defense, +10 at >= 4 stars, -5 weak defense, vacated flag.</summary>
    public static class TitleLogic
    {
        public static int StartPrestige(bool vacated) =>
            vacated ? Balance.TitlePrestigeStart - Balance.TitleVacatedStartPenalty : Balance.TitlePrestigeStart;

        /// <summary>A weak defense (opponent popularity below threshold, or quality at/below 2 stars) costs prestige.</summary>
        public static DefenseOutcome ClassifyDefense(double stars, int opponentPopularity)
        {
            if (opponentPopularity < Balance.TitleWeakDefenseOpponentPopularity || stars <= Balance.TitleWeakDefenseStars) return DefenseOutcome.Weak;
            return stars >= Balance.TitleDefenseGreatStars ? DefenseOutcome.Great : DefenseOutcome.Solid;
        }

        /// <summary>Apply a successful defense. Returns the prestige delta.</summary>
        public static int ApplyDefense(TitleState t, double stars, int opponentPopularity)
        {
            int delta;
            switch (ClassifyDefense(stars, opponentPopularity))
            {
                case DefenseOutcome.Great: delta = Balance.TitleDefenseGreatGain; break;
                case DefenseOutcome.Solid: delta = Balance.TitleDefenseGain; break;
                default: delta = -Balance.TitleWeakDefenseLoss; break;
            }
            int before = t.Prestige;
            t.Prestige = Math.Max(Balance.TitlePrestigeMin, Math.Min(Balance.TitlePrestigeMax, t.Prestige + delta));
            t.Defenses++;
            return t.Prestige - before;
        }

        /// <summary>The player wins a title: new reign starting at 50 (lower if the last reign ended vacated).</summary>
        public static void CrownPlayer(TitleState t, string playerName, int week)
        {
            t.Prestige = StartPrestige(t.Vacated);
            t.Vacated = false;
            t.Vacant = false;
            t.ChampionId = "";
            t.ChampionName = playerName;
            t.ChampionIsPlayer = true;
            t.ReignStartWeek = week;
            t.Defenses = 0;
            t.LastTitleMatchWeek = week;
        }
    }
}
