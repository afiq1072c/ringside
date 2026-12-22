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

        /// <summary>One line on what the plan does and who it beats.</summary>
        public static string Describe(GamePlan p)
        {
            switch (p)
            {
                case GamePlan.WorkLeg: return "Kicks and holds on the leg. Beats opponents who live on speed.";
                case GamePlan.StrikeFirst: return "Lead with strikes. Beats opponents who can't take a shot.";
                case GamePlan.WearDown: return "Long holds. Beats opponents who tire.";
                case GamePlan.GoForBroke: return "Big moves only. For when they are the better wrestler.";
                default: return "No plan. Nothing gained, nothing risked.";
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

        /// <summary>The corner's read on the opposition, for the Tale of the Tape. It names the weakness, not the button.</summary>
        public static string Scouting(IList<WrestlerSnapshot> own, IList<WrestlerSnapshot> opposition)
        {
            string who = opposition.Count > 1 ? "They" : opposition[0].Name;
            string s = who + (opposition.Count > 1 ? " have" : " has") + " no obvious hole.";
            double best = Balance.PlanCallFit;
            foreach (var p in All)
            {
                double f = Fit(p, own, opposition);
                if (f < best) continue;
                best = f;
                bool many = opposition.Count > 1;
                s = p == GamePlan.WorkLeg ? who + (many ? " live" : " lives") + " on speed."
                  : p == GamePlan.StrikeFirst ? who + (many ? " don't" : " doesn't") + " take a shot well."
                  : p == GamePlan.WearDown ? who + (many ? " tire" : " tires") + " as it goes long."
                  : who + (many ? " are" : " is") + " the better wrestler on paper.";
            }
            return "SCOUTING: " + s;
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
