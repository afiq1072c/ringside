using System.Linq;
using NUnit.Framework;
using Ringside.Career;
using Ringside.Sim;
using Ringside.World;

namespace Ringside.Tests.Career
{
    /// <summary>Rivalries, titles, marked man, the rival arc.</summary>
    public class RivalryTitleTests
    {
        static CareerManager Fresh(int seed, bool playerWins, double stars = 2.5)
        {
            var o = CareerTestUtil.Options(seed, stars);
            o.SimOverride = cfg => CareerTestUtil.Result(cfg, playerWins);
            return CareerManager.NewCareer(o);
        }

        /// <summary>Train (or rehab when hurt) one week. Never presence (no promo callouts) so the meter math is exact.</summary>
        static void Week(CareerManager cm)
        {
            if (cm.IsInjured || cm.Player.Injury.StatPenalty > 0) cm.Rehab(); else cm.Train(StatType.Stamina);
        }

        [Test]
        public void Rivalry_MeetingsBuildMeter_GrudgeAt100_ResolutionResets()
        {
            var cm = Fresh(6161, true);
            cm.Train(StatType.Power); // tutorial match
            var opp = cm.World.RosterOf("backyard").First(n => !n.IsRival);
            cm.ForcedOpponentId = opp.Id;

            int meetings = 0;
            while (meetings < 3)
            {
                int before = cm.Save.MatchHistory.Count;
                Week(cm);
                if (cm.Save.MatchHistory.Count > before && cm.Save.MatchHistory.Last().OpponentId == opp.Id) meetings++;
            }
            var r = cm.Rivalry(opp.Id);
            Assert.That(r.Meetings, Is.EqualTo(3));
            Assert.That(r.Meter, Is.EqualTo(3 * Balance.RivalryPerMeeting), "+15 per meeting");
            Assert.That(r.HasHistory, Is.True);
            Assert.That(r.History.Count, Is.EqualTo(3));
            Assert.That(r.PlayerWins, Is.EqualTo(3));

            // Clean handshake: -10.
            cm.AddRivalry(r, -Balance.RivalryHandshake);
            Assert.That(r.Meter, Is.EqualTo(3 * Balance.RivalryPerMeeting - Balance.RivalryHandshake));

            for (int i = 0; i < 40 && !r.GrudgeAvailable; i++) Week(cm);
            Assert.That(r.GrudgeAvailable, Is.True, "grudge unlocks at 100");
            Assert.That(r.Meter, Is.EqualTo(Balance.RivalryMax));
            Assert.That(CareerTestUtil.HasLog(cm, "GRUDGE", "100"));

            cm.ForcedOpponentId = null;
            var offer = cm.Offers.FirstOrDefault(o => o.Booking == BookingKind.Grudge);
            for (int i = 0; i < 5 && offer == null; i++) { Week(cm); offer = cm.Offers.FirstOrDefault(o => o.Booking == BookingKind.Grudge); }
            Assert.That(offer, Is.Not.Null, "one-time grudge booking");
            Assert.That(offer.OpponentId, Is.EqualTo(opp.Id));
            if (cm.IsInjured) cm.Player.Injury.WeeksRemaining = 0;
            var rep = cm.AcceptOffer(offer.Id);
            Assert.That(rep.Match.Kind, Is.EqualTo(MatchKind.Grudge));
            Assert.That(rep.Match.Stakes, Is.EqualTo(Stakes.Grudge));
            Assert.That(r.Meter, Is.EqualTo(0), "resolution resets the meter");
            Assert.That(r.GrudgeAvailable, Is.False);
            Assert.That(r.GrudgesResolved, Is.EqualTo(1));
            Assert.That(cm.Save.NotableHistory, Does.Contain("grudge:" + opp.Id));
            Assert.That(cm.Milestones.Has(MilestoneType.FirstGrudgeMatch));

            // One-time: building to 100 again does not unlock a second grudge.
            cm.AddRivalry(r, 200);
            Assert.That(r.GrudgeAvailable, Is.False);
        }

        [Test]
        public void TitleLogic_PrestigeRules()
        {
            var t = new TitleState { Name = "Test Title" };
            TitleLogic.CrownPlayer(t, "Kid", 1);
            Assert.That(t.Prestige, Is.EqualTo(50), "starts at 50");
            TitleLogic.ApplyDefense(t, 3.0, 60);
            Assert.That(t.Prestige, Is.EqualTo(55), "+5 per defense");
            TitleLogic.ApplyDefense(t, 4.0, 60);
            Assert.That(t.Prestige, Is.EqualTo(65), "+10 at >= 4 stars");
            TitleLogic.ApplyDefense(t, 2.0, 60);
            Assert.That(t.Prestige, Is.EqualTo(60), "-5 for a weak (<= 2 star) defense");
            TitleLogic.ApplyDefense(t, 4.5, 10);
            Assert.That(t.Prestige, Is.EqualTo(55), "-5 against an unpopular challenger, even if the match was great");
            Assert.That(t.Defenses, Is.EqualTo(4));
            t.Vacated = true;
            TitleLogic.CrownPlayer(t, "Kid", 2);
            Assert.That(t.Prestige, Is.EqualTo(50 - Balance.TitleVacatedStartPenalty), "vacated flag lowers the next reign's start");
            Assert.That(t.Vacated, Is.False);
        }

        static CareerManager Champion(int seed, double stars, bool keepWinning = true)
        {
            bool win = true;
            var o = CareerTestUtil.Options(seed, stars);
            o.SimOverride = cfg => CareerTestUtil.Result(cfg, win);
            var cm = CareerManager.NewCareer(o);
            cm.DisableInjuries = true;
            cm.Train(StatType.Power); // tutorial
            var t = cm.World.TopTitle("backyard");
            cm.Player.TierPopularity[0] = 50;
            cm.Save.Offers.Clear();
            cm.Save.Offers.Add(new Offer { Id = "ts", Kind = OfferKind.Booking, Booking = BookingKind.TitleShot, PromotionId = "backyard", PromotionName = "Backyard", Tier = 0, CreatedWeek = cm.Week, ExpiresWeek = cm.Week + 2, Headline = "shot" });
            cm.Player.Injury.WeeksRemaining = 0;
            cm.AcceptOffer("ts");
            Assert.That(t.ChampionIsPlayer, Is.True);
            Assert.That(cm.Save.CurrentTitleId, Is.EqualTo(t.Id));
            Assert.That(cm.Milestones.Has(MilestoneType.FirstTitle));
            return cm;
        }

        static void UntilDefense(CareerManager cm, int defenses)
        {
            var t = cm.World.Title(cm.Save.CurrentTitleId);
            for (int i = 0; i < 40 && t.Defenses < defenses; i++) { if (cm.IsInjured) cm.Player.Injury.WeeksRemaining = 0; cm.Train(StatType.Speed); }
        }

        [Test]
        public void TitleReign_InCareer_DefensesAndVacatedFlag()
        {
            var cm = Champion(7070, 3.0);
            var t = cm.World.Title(cm.Save.CurrentTitleId);
            Assert.That(t.Prestige, Is.EqualTo(Balance.TitlePrestigeStart));
            cm.Save.Rivalries.Clear();
            foreach (var n in cm.World.RosterOf("backyard")) n.Popularity = 60; // no weak challengers
            UntilDefense(cm, 1);
            Assert.That(t.Defenses, Is.EqualTo(1));
            Assert.That(t.Prestige, Is.EqualTo(55));
            cm.Options.QualityOverride = (c, r) => CareerTestUtil.Stars(4.5);
            UntilDefense(cm, 2);
            Assert.That(t.Prestige, Is.EqualTo(65));
            cm.Options.QualityOverride = (c, r) => CareerTestUtil.Stars(1.5);
            UntilDefense(cm, 3);
            Assert.That(t.Prestige, Is.EqualTo(60));
            Assert.That(cm.Save.TitleReigns.Last().Defenses, Is.EqualTo(3));

            // Lose it: the reign ends, the vacated flag drops the next champion's starting prestige.
            cm.Options.SimOverride = cfg => CareerTestUtil.Result(cfg, false);
            for (int i = 0; i < 10 && t.ChampionIsPlayer; i++) { if (cm.IsInjured) cm.Player.Injury.WeeksRemaining = 0; cm.Train(StatType.Speed); }
            Assert.That(t.ChampionIsPlayer, Is.False);
            Assert.That(cm.Save.TitleReigns.Last().EndWeek, Is.GreaterThan(0));
            Assert.That(t.Prestige, Is.EqualTo(Balance.TitlePrestigeStart - Balance.TitleVacatedStartPenalty));
            Assert.That(CareerTestUtil.HasLog(cm, "TITLE_LOSS"));
        }

        [Test]
        public void MarkedMan_ThreeWins_TougherForTwoMatches_ClearsAfterLoss()
        {
            var cm = Fresh(9191, true);
            cm.Train(StatType.Power); // tutorial (win 1)
            for (int i = 0; i < 6 && !cm.Save.MarkedMan.Active; i++) Week(cm);
            var mm = cm.Save.MarkedMan;
            Assert.That(mm.Active, Is.True, "3 straight wins at a tier");
            Assert.That(mm.MatchesRemaining, Is.EqualTo(Balance.MarkedManMatches));
            Assert.That(mm.OfferBlocksRemaining, Is.EqualTo(Balance.MarkedManOfferBlocks));

            int start = cm.Save.MatchHistory.Count;
            Week(cm); Week(cm); Week(cm);
            var next = cm.Save.MatchHistory.Skip(start).ToList();
            Assert.That(next.Count, Is.EqualTo(3));
            int target = Balance.OpponentStatBase[cm.Player.Tier + 1];
            for (int i = 0; i < 2; i++)
            {
                var npc = cm.World.Npc(next[i].OpponentId);
                Assert.That(next[i].Config.TeamB[0].StatAverage, Is.GreaterThanOrEqualTo(System.Math.Max(npc.StatAverage(), target - 1)), "+1 tier difficulty");
            }
            var third = cm.World.Npc(next[2].OpponentId);
            Assert.That(next[2].Config.TeamB[0].StatAverage, Is.EqualTo(third.StatAverage()).Within(0.01), "only for 2 matches");

            cm.Options.SimOverride = cfg => CareerTestUtil.Result(cfg, false);
            if (mm.Active) Week(cm);
            Assert.That(mm.Active, Is.False, "clears after a loss (or 4 weeks)");
        }

        [Test]
        public void MarkedMan_ClearsAfterFourWeeks_AndBlocksOneHigherOffer()
        {
            var cm = Fresh(9292, true);
            cm.Train(StatType.Power);
            for (int i = 0; i < 6 && !cm.Save.MarkedMan.Active; i++) Week(cm);
            var mm = cm.Save.MarkedMan;
            Assert.That(mm.Active);
            int started = mm.StartWeek;
            // Qualify for tier 1 offers while marked: the first one that rolls is blocked.
            cm.Player.TierPopularity[0] = 100;
            cm.Player.Prestige = 500;
            for (int i = 0; i < Balance.MarkedManWeeks && mm.Active; i++) cm.Rest();
            Assert.That(CareerTestUtil.HasLog(cm, "MARKED_MAN", "blocked"), "one higher-tier offer blocked");
            Assert.That(CareerTestUtil.Logs(cm, "MARKED_MAN").Count(e => e.Detail.Contains("blocked")), Is.EqualTo(1));
            Assert.That(mm.Active, Is.False);
            Assert.That(cm.Week - started, Is.LessThanOrEqualTo(Balance.MarkedManWeeks + 1), "clears after 4 weeks");
        }

        [Test]
        public void Rival_StaysWithinOneTier_AndPlayerFallNeverDropsRival()
        {
            var cm = CareerManager.NewCareer(CareerTestUtil.Options(2121));
            int climbs = 0;
            int lastDown = -100;
            for (int w = 0; w < 500; w++)
            {
                int gen = cm.Save.Generation;
                int rivalBefore = cm.Rival.Tier;
                int playerBefore = cm.Player.Tier;
                cm.QuickWeek();
                if (cm.Save.Generation != gen) continue; // mentor mode: new generation, new rival
                int pt = cm.Player.Tier, rt = cm.Rival.Tier;
                if (pt < playerBefore) lastDown = cm.Week;
                Assert.That(rt, Is.GreaterThanOrEqualTo(rivalBefore), "the rival never drops (and never drops because you fell)");
                Assert.That(rt, Is.GreaterThanOrEqualTo(pt - 1), "rival keeps within one tier below");
                if (cm.Week - lastDown > 30) Assert.That(rt, Is.LessThanOrEqualTo(pt + 1), "rival keeps within one tier above");
                if (rt > rivalBefore) climbs++;
            }
            Assert.That(climbs, Is.GreaterThanOrEqualTo(3), "the rival climbs in parallel");
            Assert.That(CareerTestUtil.Logs(cm, "RIVAL_NEWS"), Is.Not.Empty);
        }

        [Test]
        public void World_HasChampionsContendersNewsAndMarquee()
        {
            var cm = CareerManager.NewCareer(CareerTestUtil.Options(1001));
            foreach (var t in cm.World.Titles)
            {
                Assert.That(t.Prestige, Is.InRange(0, 100));
                Assert.That(t.Contenders.Count, Is.GreaterThan(0));
            }
            Assert.That(PresetWrestlers.Opponents.Length, Is.EqualTo(8));
            foreach (var w in PresetWrestlers.Opponents)
            {
                Assert.That(w.Traits.Length, Is.InRange(2, 3));
                Assert.That(w.Hometown + w.Dream + w.Fear + w.Taunt, Is.Not.Empty);
            }
            var kinds = new System.Collections.Generic.HashSet<MarqueeKind>();
            for (int w = 0; w < 120; w++) { cm.QuickWeek(); kinds.Add(cm.World.Marquee.Kind); }
            Assert.That(cm.World.News.Count, Is.GreaterThan(20));
            Assert.That(kinds.Count, Is.GreaterThan(2));
        }
        [Test]
        public void MovingUpAsChampion_MeansOneLastDefence_NotAStrippedBelt()
        {
            int farewells = 0, defended = 0;
            for (int seed = 1; seed <= 30; seed++)
            {
                var cm = CareerManager.NewCareer(CareerTestUtil.Options(seed));
                for (int i = 0; i < 100; i++)
                {
                    while (cm.PendingFall == null && cm.Events.Count > 0) cm.ResolveEvent(cm.Events[0].Id, 0);
                    cm.QuickWeek();
                }
                var history = cm.Save.History;
                defended += history.Count(e => e.Type == "TITLE_HANDOVER");
                for (int i = 0; i < history.Count; i++)
                {
                    if (history[i].Type != "FAREWELL") continue;
                    farewells++;
                    var after = history.Skip(i + 1).FirstOrDefault(e => e.Type == "TITLE_HANDOVER" || e.Type == "TITLE_LOSS" || e.Type == "TITLE_VACATED");
                    if (after == null) Assert.That(cm.Save.FarewellTitleId, Is.Not.Empty, "seed " + seed + ": still to be defended");
                }
                Assert.That(history.Count(e => e.Type == "TITLE_VACATED" && e.Detail.Contains("left Tier") && !e.Detail.Contains("Tag")), Is.LessThanOrEqualTo(history.Count(e => e.Type == "TIER_DOWN")), "seed " + seed);
            }
            Assert.That(farewells, Is.GreaterThan(5));
            Assert.That(defended, Is.GreaterThan(0));
        }
        [Test]
        public void TagChampionsMovingUp_DefendOnceAsWell()
        {
            int farewells = 0, ended = 0;
            for (int seed = 1; seed <= 30; seed++)
            {
                var cm = CareerManager.NewCareer(CareerTestUtil.Options(seed));
                string belt = null;
                for (int i = 0; i < 100 && belt == null; i++)
                {
                    while (cm.PendingFall == null && cm.Events.Count > 0) cm.ResolveEvent(cm.Events[0].Id, 0);
                    cm.QuickWeek();
                    var t = cm.World.TagTitle(cm.Save.HomePromotionId);
                    if (t != null && cm.Save.Partner.Active && cm.Player.Tier >= 1 && cm.Player.Tier < Balance.MaxTier)
                    {
                        belt = t.Id; cm.Save.CurrentTagTitleId = t.Id;
                        t.Vacant = false; t.ChampionIsPlayer = true; t.ChampionId = ""; t.PartnerId = "";
                    }
                }
                if (belt == null) continue;
                for (int i = 0; i < 80; i++)
                {
                    while (cm.PendingFall == null && cm.Events.Count > 0) cm.ResolveEvent(cm.Events[0].Id, 0);
                    cm.QuickWeek();
                    if (cm.Save.FarewellTagTitleId != belt) continue;
                    farewells++;
                    for (int w = 0; w < 20 && cm.Save.FarewellTagTitleId == belt; w++) cm.QuickWeek();
                    if (cm.Save.FarewellTagTitleId != belt) ended++;
                    break;
                }
            }
            TestContext.Progress.WriteLine("TAGFAREWELL " + farewells + " " + ended);
            Assert.That(ended, Is.EqualTo(farewells), "a farewell never hangs");
            Assert.That(farewells, Is.GreaterThan(0));
        }
    }
}
