using System;
using System.Collections.Generic;
using Ringside.World;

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

        // ------------------------------------------------------------------ the school

        public const int SchoolSteps = 3;
        static readonly string[] SchoolNames = { "Rosa Quill", "Dev Okafor", "Ida Berg", "Sol Ferreira", "Kit Marsh", "Ren Tanaka" };

        public int SchoolLevel => _s.SchoolLevel;
        public string SchoolFounder => _s.SchoolFounder;
        public IReadOnlyList<string> SchoolGraduates => _s.SchoolGraduates ?? (_s.SchoolGraduates = new List<string>());

        /// <summary>A name in the business: it opens once somebody of yours has reached the top.</summary>
        public bool SchoolUnlocked => _s.SchoolLevel > 0 || _s.Player.HighestTier >= Balance.MaxTier || _s.HallOfFame.Exists(h => h.PeakTier >= Balance.MaxTier);

        public int SchoolStepCost => _s.SchoolLevel < SchoolSteps ? Balance.SchoolCosts[_s.SchoolLevel] : 0;
        public int SchoolUpkeep => _s.SchoolLevel * Balance.SchoolUpkeepPerStep;

        public static string SchoolStepName(int step) => step == 1 ? "Open a school" : step == 2 ? "A second ring" : step == 3 ? "Your name over the door" : "";

        public static string SchoolStepEffect(int step) => step == 1 ? "Students arrive. Your next wrestler starts stronger."
            : step == 2 ? "More students. The next wrestler starts stronger still." : step == 3 ? "A graduate joins the roster every year." : "";

        public bool CanBuySchool => _pending == null && PendingFall == null && _s.SchoolLevel < SchoolSteps && SchoolUnlocked && _s.Player.Money >= SchoolStepCost;

        /// <summary>Pay for the next step. Takes no week.</summary>
        public bool BuySchool()
        {
            if (!CanBuySchool) return false;
            _s.Player.Money -= SchoolStepCost;
            if (_s.SchoolLevel++ == 0) { _s.SchoolUpkeepWeek = _s.Week + Balance.SchoolYearWeeks; _s.SchoolFounder = _s.Player.Name; }
            _s.Player.Legacy += Balance.SchoolLegacy;
            Log("SCHOOL", SchoolStepName(_s.SchoolLevel) + ". " + (_s.SchoolLevel == SchoolSteps ? "The thing is built: it will outlast every career in it." : "The gym is louder than it was."));
            return true;
        }

        /// <summary>Once a year the school is paid for, and a finished one sends somebody out into the business.</summary>
        void SchoolWeek()
        {
            if (_s.SchoolLevel == 0 || _s.Week < _s.SchoolUpkeepWeek) return;
            _s.SchoolUpkeepWeek = _s.Week + Balance.SchoolYearWeeks;
            if (_s.Player.Money < SchoolUpkeep) { Log("SCHOOL", "No money for the school this year. It gets by, just."); return; }
            _s.Player.Money -= SchoolUpkeep;
            if (_s.SchoolLevel < SchoolSteps) { Log("SCHOOL", "Another year of the school paid for."); return; }
            var pd = PresetWrestlers.Promotion(_s.HomePromotionId);
            var rng = CareerRng.For(_s.Seed, _s.Week, CareerRng.StreamEvents, 83);
            var kid = WorldState.FromTemplate(PresetWrestlers.Generate(rng, pd.Tier), pd.Tier, pd.Id, false);
            int n = SchoolGraduates.Count;
            kid.Name = SchoolNames[n % SchoolNames.Length] + (n >= SchoolNames.Length ? " II" : "");
            _s.World.AddNpc(kid, rng);
            _s.SchoolGraduates.Add(kid.Name);
            _s.Player.Legacy += Balance.SchoolGraduateLegacy;
            Log("SCHOOL", kid.Name + " graduates from your school and signs with " + pd.Name + ".");
            _s.World.AddNews(new NewsItem { Week = _s.Week, Tier = pd.Tier, Kind = "player_tier", Headline = kid.Name + ", out of " + _s.SchoolFounder + "'s school, makes a debut" });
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
