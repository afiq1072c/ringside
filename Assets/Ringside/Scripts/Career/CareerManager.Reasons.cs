using System;
using System.Linq;
using Ringside.World;

namespace Ringside.Career
{
    /// <summary>
    /// Nothing is "just a weekly show": each has something small riding on it, named before the bell and paid for winning.
    /// Choices made between matches also come back weeks later. Tunables: Balance.Reasons.cs.
    /// </summary>
    public sealed partial class CareerManager
    {
        static readonly string[] ShowReasons = { "Win bonus night", "A scout is watching", "Main event try-out", "Hometown crowd", "Cameras rolling" };
        // For a champion, or anybody in the biggest company: nobody is scouting them or trying them out any more.
        const string SellOut = "Sell-out night", TvMain = "TV main event", YoungName = "A young name to test";

        /// <summary>The biggest company, or a belt round the waist.</summary>
        bool AtTheTop => _s.Player.Tier >= Balance.MaxTier || !string.IsNullOrEmpty(_s.CurrentTitleId);

        /// <summary>Weeks in a row in the biggest company (0 below it). The story reads this to speak of a farewell.</summary>
        public int WeeksAtTop => _s.Player.Tier >= Balance.MaxTier ? _s.Week - _s.Player.WeekEnteredTier : 0;

        /// <summary>Whether the farewell run can be started now.</summary>
        public bool FarewellOpen => CanStartFinalRun();

        string ShowReason(NpcWrestler opponent)
        {
            int roll = CareerRng.Hash(_s.Seed, _s.Week, CareerRng.StreamEvents, 67);
            if (!AtTheTop) return ShowReasons[roll % ShowReasons.Length];
            var reasons = opponent != null && opponent.Age <= Balance.YoungNameMaxAge
                ? new[] { SellOut, TvMain, YoungName, YoungName, ShowReasons[0] }
                : new[] { SellOut, TvMain, ShowReasons[0], ShowReasons[3], ShowReasons[4] };
            return reasons[roll % reasons.Length];
        }

        void ReasonAfterMatch(PendingMatch pm, bool won)
        {
            if (!won || Array.IndexOf(ShowReasons, pm.Label) < 0 && pm.Label != SellOut && pm.Label != TvMain && pm.Label != YoungName) return;
            var p = _s.Player;
            string got;
            if (pm.Label == SellOut) { int gate = Balance.TierPay[pm.Tier] * Balance.SellOutPayShare; p.Money += gate; got = "a $" + gate + " share of the gate"; }
            else if (pm.Label == TvMain) { p.Legacy += Balance.TvMainLegacy; got = "one more night people will remember: +" + Balance.TvMainLegacy + " legacy"; }
            else if (pm.Label == YoungName) { AddConfidence(Balance.ShowHomeConfidence); got = "not yet, kid: +" + Balance.ShowHomeConfidence + " confidence"; }
            else if (pm.Label == ShowReasons[0]) { int money = Math.Max(Balance.ShowBonusMinMoney, Balance.TierPay[pm.Tier]); p.Money += money; got = "a $" + money + " bonus"; }
            else if (pm.Label == ShowReasons[1]) { AddPrestige(Balance.ShowScoutPrestige); got = "the scout takes your name down"; }
            else if (pm.Label == ShowReasons[2]) { AddPopularity(Balance.ShowTryOutPopularity); got = "+" + Balance.ShowTryOutPopularity + " popularity"; }
            else if (pm.Label == ShowReasons[3]) { AddConfidence(Balance.ShowHomeConfidence); got = "+" + Balance.ShowHomeConfidence + " confidence"; }
            else { AddPopularity(Balance.ShowCameraPopularity); got = "a clip that travels: +" + Balance.ShowCameraPopularity + " popularity"; }
            Log("SHOW", pm.Label + ": " + got + ".");
        }

        /// <summary>A hand shaken is a favour owed; a hand or an offer refused is remembered.</summary>
        void RememberKindness(string npcId)
        {
            Feud.FriendId = npcId;
            Feud.FriendWeek = _s.Week + Balance.FavourReturnsWeeks;
        }

        void RememberSlight(string npcId)
        {
            Feud.GrudgeId = npcId;
        }

        void FavourWeek()
        {
            var f = Feud;
            if (string.IsNullOrEmpty(f.FriendId) || _s.Week < f.FriendWeek) return;
            var n = _s.World.Npc(f.FriendId);
            f.FriendId = "";
            if (n == null || n.Retired || n.PromotionId != _s.HomePromotionId || n.Id == Feud.OpponentId && Feud.Active) return;
            var p = _s.Player;
            p.Wear = Math.Max(0, p.Wear - Balance.FavourWearRelief);
            AddPopularity(Balance.FavourPopularity);
            Log("FAVOUR", n.Name + " has not forgotten the handshake, and runs in when three men jump you after a show: -" + Balance.FavourWearRelief + " wear, +" + Balance.FavourPopularity + " popularity.");
            _s.World.AddNews(new NewsItem { Week = _s.Week, Tier = p.Tier, Kind = "player_tier", Headline = n.Name + " comes to " + p.Name + "'s rescue" });
        }
    }
}
