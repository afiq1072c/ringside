using System;

namespace Ringside.Career
{
    /// <summary>
    /// What a purse is for: a physio takes wear off without spending a week, and a private coach makes training count
    /// for more and go further for a while. Neither is needed; both are worth it at the top, where the money piles up.
    /// Tunables: Balance.Spend.cs.
    /// </summary>
    /// <summary>The big things money buys, each seen in a room.</summary>
    public enum Purchase { GymKit, IceBath, Entrance }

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

        public bool Owns(Purchase what) => what == Purchase.GymKit ? _s.OwnsGymKit : what == Purchase.IceBath ? _s.OwnsIceBath : _s.OwnsEntrance;

        public int PurchaseCost(Purchase what) => what == Purchase.GymKit ? Balance.GymKitCost : what == Purchase.IceBath ? Balance.IceBathCost : Balance.EntranceCost;

        public string PurchaseEffect(Purchase what) => what == Purchase.GymKit ? "Every training session gives a little more."
            : what == Purchase.IceBath ? "Injuries end a week sooner and rest heals more." : "More popularity from every match.";

        public bool CanBuy(Purchase what) => _pending == null && PendingFall == null && !Owns(what) && _s.Player.Money >= PurchaseCost(what);

        /// <summary>Buy it. Takes no week.</summary>
        public bool Buy(Purchase what)
        {
            if (!CanBuy(what)) return false;
            _s.Player.Money -= PurchaseCost(what);
            if (what == Purchase.GymKit) { _s.OwnsGymKit = true; Log("SPEND", "A new power rack and a lit sign go up in the gym."); }
            else if (what == Purchase.IceBath) { _s.OwnsIceBath = true; Log("SPEND", "A steel ice bath is bolted down in the locker room."); }
            else { _s.OwnsEntrance = true; Log("SPEND", _s.Player.Name + " has a gold robe now, and lights and smoke to walk out in."); }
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
            Balance.TrainBaseGain + (s.HallOfFame.Count > 0 ? Balance.TrainLegendTrainerBonus : 0) + (s.Week < s.CoachUntilWeek ? Balance.CoachGain : 0) + (s.OwnsGymKit ? Balance.GymKitGain : 0);

        /// <summary>The quick week spends only out of plenty.</summary>
        void QuickSpend()
        {
            var p = _s.Player;
            if (p.Wear >= Balance.QuickWeekRestWear - 15 && p.Money >= 2 * PhysioCost) HirePhysio();
        }
    }
}
