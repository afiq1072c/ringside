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

        string ShowReason() => ShowReasons[CareerRng.Hash(_s.Seed, _s.Week, CareerRng.StreamEvents, 67) % ShowReasons.Length];

        void ReasonAfterMatch(PendingMatch pm, bool won)
        {
            if (!won || Array.IndexOf(ShowReasons, pm.Label) < 0) return;
            var p = _s.Player;
            string got;
            if (pm.Label == ShowReasons[0]) { int money = Math.Max(Balance.ShowBonusMinMoney, Balance.TierPay[pm.Tier]); p.Money += money; got = "a $" + money + " bonus"; }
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
