using System;

namespace Ringside.Career
{
    /// <summary>
    /// What a purse is for: a physio takes wear off without spending a week, and a private coach makes training count
    /// for more and go further for a while. Neither is needed; both are worth it at the top, where the money piles up.
    /// Tunables: Balance.Spend.cs.
    /// </summary>
    public sealed partial class CareerManager
    {
        public int PhysioCost => Math.Max(Balance.PhysioMinCost, Balance.TierPay[_s.Player.Tier] * Balance.PhysioFees);
        public int CoachCost => Math.Max(Balance.CoachMinCost, Balance.TierPay[_s.Player.Tier] * Balance.CoachFees);
        public int CoachWeeksLeft => Math.Max(0, _s.CoachUntilWeek - _s.Week);
        public int PhysioWaitWeeks => Math.Max(0, _s.PhysioReadyWeek - _s.Week);

        public bool CanHirePhysio => _pending == null && PendingFall == null && _s.Player.Wear > 0 && PhysioWaitWeeks == 0 && _s.Player.Money >= PhysioCost;
        public bool CanHireCoach => _pending == null && PendingFall == null && CoachWeeksLeft == 0 && _s.Player.Money >= CoachCost;

        /// <summary>Pay for a physio. Takes no week.</summary>
        public bool HirePhysio()
        {
            if (!CanHirePhysio) return false;
            var p = _s.Player;
            p.Money -= PhysioCost;
            p.Wear = Math.Max(0, p.Wear - Balance.PhysioWearRelief);
            _s.PhysioReadyWeek = _s.Week + Balance.PhysioEveryWeeks;
            Log("SPEND", "A week's worth of physio in one afternoon. Body wear is down to " + p.Wear + ".");
            return true;
        }

        /// <summary>Hire a private coach for the next weeks. Takes no week.</summary>
        public bool HireCoach()
        {
            if (!CanHireCoach) return false;
            _s.Player.Money -= CoachCost;
            _s.CoachUntilWeek = _s.Week + Balance.CoachWeeks;
            Log("SPEND", "Hired a private coach for " + Balance.CoachWeeks + " weeks.");
            return true;
        }

        /// <summary>The training cap right now: the level's, or past it with a coach.</summary>
        public static int TrainCap(CareerSave s)
        {
            int cap = Balance.TrainStatCap[Math.Max(0, Math.Min(Balance.MaxTier, s.Player.Tier))];
            return s.Week < s.CoachUntilWeek ? Math.Min(Balance.StatMax, cap + Balance.CoachCapBonus) : cap;
        }

        /// <summary>The cap for one stat: the level's, less what this wrestler's type gives up.</summary>
        public static int TrainCap(CareerSave s, StatType st)
        {
            int tier = Math.Max(0, Math.Min(Balance.MaxTier, s.Player.Tier));
            return TrainCap(s) - (Balance.TrainStatCap[tier] - Balance.ArchetypeCap(tier, (int)s.Player.Archetype, (int)st));
        }

        /// <summary>What a session is worth before diminishing returns and the gym fee.</summary>
        public static int TrainBase(CareerSave s) =>
            Balance.TrainBaseGain + (s.HallOfFame.Count > 0 ? Balance.TrainLegendTrainerBonus : 0) + (s.Week < s.CoachUntilWeek ? Balance.CoachGain : 0);

        /// <summary>The quick week spends only out of plenty.</summary>
        void QuickSpend()
        {
            var p = _s.Player;
            if (p.Wear >= Balance.QuickWeekRestWear - 15 && p.Money >= 2 * PhysioCost) HirePhysio();
        }
    }
}
