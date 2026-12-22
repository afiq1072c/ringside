using System;
using System.Collections.Generic;

namespace Ringside.Sim
{
    /// <summary>
    /// What each game plan is good against. Fit reads the opposition's own strengths and weaknesses (not how much
    /// better or worse they are than you), so nearly every opponent has a right answer and a wrong one.
    /// </summary>
    public static class GamePlans
    {
        public static readonly GamePlan[] All = { GamePlan.None, GamePlan.WorkLeg, GamePlan.StrikeFirst, GamePlan.WearDown, GamePlan.GoForBroke };

        public static string Name(GamePlan p)
        {
            switch (p)
            {
                case GamePlan.WorkLeg: return "Work the leg";
                case GamePlan.StrikeFirst: return "Strike early";
                case GamePlan.WearDown: return "Wear them down";
                case GamePlan.GoForBroke: return "Go for broke";
                default: return "Just wrestle";
            }
        }

        /// <summary>What you do and what it costs. It never says who it beats: that is the player's call from the scouting.</summary>
        public static string Describe(GamePlan p)
        {
            switch (p)
            {
                case GamePlan.WorkLeg: return "Chop at the leg. Slow start, strong finish, better match.";
                case GamePlan.StrikeFirst: return "Hit first and hard. Fast start, fades late, fewer stars.";
                case GamePlan.WearDown: return "Long holds. Easy on your body, quiet crowd, fewer stars.";
                case GamePlan.GoForBroke: return "Huge risks. More stars, but more wear and injuries.";
                default: return "The safe middle. Nothing gained, nothing risked.";
            }
        }

        /// <summary>-1 (exactly the wrong plan) .. 1 (exactly the right one). None is always 0.</summary>
        public static double Fit(GamePlan plan, IList<WrestlerSnapshot> own, IList<WrestlerSnapshot> opposition)
        {
            double speed = 0, tough = 0, stamina = 0, theirs = 0, mine = 0;
            foreach (var o in opposition) { speed += o.Speed; tough += o.Toughness; stamina += o.Stamina; theirs += o.StatAverage; }
            foreach (var w in own) mine += w.StatAverage;
            int n = Math.Max(1, opposition.Count);
            speed /= n; tough /= n; stamina /= n; theirs /= n; mine /= Math.Max(1, own.Count);
            double fit;
            switch (plan)
            {
                case GamePlan.WorkLeg: fit = (speed - theirs) / Balance.PlanFitStatGap; break;
                case GamePlan.StrikeFirst: fit = (theirs - tough) / Balance.PlanFitStatGap; break;
                case GamePlan.WearDown: fit = (theirs - stamina) / Balance.PlanFitStatGap; break;
                case GamePlan.GoForBroke: fit = (theirs - mine) / Balance.PlanUnderdogStatGap; break;
                default: return 0;
            }
            return Math.Max(-1, Math.Min(1, fit));
        }

        /// <summary>
        /// The corner's read on the opposition: what they saw, never which button to press. Their clearest weakness,
        /// and a strength worth steering clear of.
        /// </summary>
        public static string Scouting(IList<WrestlerSnapshot> own, IList<WrestlerSnapshot> opposition)
        {
            string hole = Seen(Best(own, opposition), Who(opposition), opposition.Count > 1);
            GamePlan wall = GamePlan.None;
            double worst = -Balance.PlanWarnFit;
            for (var p = GamePlan.WorkLeg; p <= GamePlan.WearDown; p++)
            {
                double f = Fit(p, own, opposition);
                if (f <= worst) { worst = f; wall = p; }
            }
            bool many = opposition.Count > 1;
            string warn = wall == GamePlan.WorkLeg ? (many ? "They plant their feet." : "Not one to run around.")
                        : wall == GamePlan.StrikeFirst ? "Can take a punch all night."
                        : wall == GamePlan.WearDown ? "Never seems to get tired."
                        : "";
            if (hole.Length == 0) hole = "Nothing jumps off the tape about " + Who(opposition) + ".";
            return warn.Length == 0 ? hole : hole + " " + warn;
        }

        /// <summary>The plan that suits this opposition clearly enough to matter, or None.</summary>
        public static GamePlan Best(IList<WrestlerSnapshot> own, IList<WrestlerSnapshot> opposition)
        {
            var best = GamePlan.None;
            double top = Balance.PlanCallFit;
            foreach (var p in All)
            {
                double f = Fit(p, own, opposition);
                if (f >= top && p != GamePlan.None) { top = f; best = p; }
            }
            return best;
        }

        static string Who(IList<WrestlerSnapshot> opposition) => opposition.Count > 1 ? "these two" : opposition[0].Name;

        static string Seen(GamePlan weakness, string who, bool many)
        {
            string name = char.ToUpperInvariant(who[0]) + who.Substring(1);
            switch (weakness)
            {
                case GamePlan.WorkLeg: return name + (many ? " do their" : " does their") + " damage on the move.";
                case GamePlan.StrikeFirst: return "One clean shot and " + who + (many ? " wobble." : " wobbles.");
                case GamePlan.WearDown: return name + (many ? " were" : " was") + " blowing hard late on the last tapes.";
                case GamePlan.GoForBroke: return name + (many ? " have" : " has") + " the better of you on paper.";
                default: return "";
            }
        }

        /// <summary>One line after the match so the player learns the read. "" when there is nothing to say.</summary>
        public static string Debrief(MatchConfig cfg)
        {
            if (!Balance.GamePlanEnabled || cfg.Tutorial) return "";
            var plan = cfg.PlanA;
            var best = Best(cfg.TeamA, cfg.TeamB);
            bool many = cfg.TeamB.Count > 1;
            string who = Who(cfg.TeamB);
            if (plan == GamePlan.None)
                return best == GamePlan.None ? "No plan, and there was no clear hole to go after."
                    : "You went in without a plan. " + Seen(best, who, many) + " Something to use.";
            double fit = Fit(plan, cfg.TeamA, cfg.TeamB);
            string read = fit >= Balance.PlanCallFit ? "was a good read and helped you."
                        : fit <= -Balance.PlanCallFit ? "was the wrong read and cost you." + (best == GamePlan.None ? "" : " " + Seen(best, who, many))
                        : "made little difference against " + who + ".";
            string trade = plan == GamePlan.WorkLeg ? " The leg work added to the stars."
                         : plan == GamePlan.StrikeFirst ? " The quick style cost some stars."
                         : plan == GamePlan.WearDown ? " It saved your body but cost stars."
                         : " The risks lifted the stars and wore you down.";
            return Name(plan) + " " + read + trade;
        }

        /// <summary>The moves the plan leans on.</summary>
        public static bool Suits(GamePlan plan, MoveDef mv)
        {
            switch (plan)
            {
                case GamePlan.WorkLeg: return mv == MoveCatalog.Kick || mv == MoveCatalog.DropToeHold || mv == MoveCatalog.Dropkick || mv.Kind == MoveKind.RestHold;
                case GamePlan.StrikeFirst: return mv.Kind == MoveKind.Strike;
                case GamePlan.WearDown: return mv.Kind == MoveKind.RestHold || mv == MoveCatalog.Wristlock || mv == MoveCatalog.SideHeadlock || mv == MoveCatalog.ArmWringer;
                case GamePlan.GoForBroke: return mv.IsBig;
                default: return false;
            }
        }
    }

    /// <summary>The moveset picker's list: moves that have their own animation and come up in ordinary matches.</summary>
    public static class Moveset
    {
        public static readonly MoveDef[] Pickable =
        {
            MoveCatalog.Punch, MoveCatalog.Kick, MoveCatalog.Clothesline, MoveCatalog.Slam, MoveCatalog.Dropkick, MoveCatalog.Lariat,
            MoveCatalog.CornerSplash, MoveCatalog.Spinebuster, MoveCatalog.BackBodyDrop, MoveCatalog.Ddt, MoveCatalog.GermanSuplex,
            MoveCatalog.ElbowDrop, MoveCatalog.Moonsault,
        };

        /// <summary>A Powerhouse never goes up for the moonsault, so favouring it would do nothing.</summary>
        public static bool Offered(MoveDef move, Archetype archetype) => move != MoveCatalog.Moonsault || archetype != Archetype.Powerhouse;

        public static bool IsPickable(string name)
        {
            foreach (var m in Pickable) if (m.Name == name) return true;
            return false;
        }
    }
}
