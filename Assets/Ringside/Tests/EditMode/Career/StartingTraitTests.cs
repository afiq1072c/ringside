using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Ringside.Career;
using Ringside.Sim;

namespace Ringside.Tests.Career
{
    /// <summary>Starting-trait picks: three per archetype, the pick is applied, each new trait fires and stays small, old saves load.</summary>
    public class StartingTraitTests
    {
        static readonly Trait[] NewTraits =
        {
            Trait.BruteForce, Trait.Juggernaut, Trait.SubmissionSpecialist, Trait.CounterWrestler,
            Trait.Daredevil, Trait.SpringboardArtist, Trait.MicWorker,
        };

        static IEnumerable<Archetype> Archetypes() => Enum.GetValues(typeof(Archetype)).Cast<Archetype>();

        [Test]
        public void EveryArchetype_OffersAtLeastThreeDistinctTraits_DefaultFirst()
        {
            var all = new HashSet<Trait>();
            foreach (var a in Archetypes())
            {
                var opts = StartingTraits.For(a);
                Assert.That(opts.Length, Is.GreaterThanOrEqualTo(3), a.ToString());
                Assert.That(opts.Distinct().Count(), Is.EqualTo(opts.Length), a + " options are distinct");
                Assert.That(opts, Has.None.EqualTo(Trait.None));
                Assert.That(opts, Has.None.EqualTo(Trait.OldLion).And.None.EqualTo(Trait.RingGeneral).And.None.EqualTo(Trait.Mentor), "veteran / legacy traits stay gated");
                Assert.That(StartingTraits.Default(a), Is.EqualTo(opts[0]));
                foreach (var t in opts) all.Add(t);
            }
            Assert.That(all.Count, Is.GreaterThanOrEqualTo(12), "no two archetypes share an option");
        }

        [Test]
        public void Default_IsTheOriginalArchetypeTrait()
        {
            Assert.That(StartingTraits.Default(Archetype.Powerhouse), Is.EqualTo(Trait.IronWill));
            Assert.That(StartingTraits.Default(Archetype.Technician), Is.EqualTo(Trait.Veteran));
            Assert.That(StartingTraits.Default(Archetype.HighFlyer), Is.EqualTo(Trait.ComebackKid));
            Assert.That(StartingTraits.Default(Archetype.Showman), Is.EqualTo(Trait.Showman));
            foreach (var a in Archetypes())
            {
                var cm = CareerManager.NewCareer(new CareerOptions { Seed = 77, Archetype = a, Name = "Kid" });
                Assert.That(cm.Player.Traits, Is.EqualTo(new List<Trait> { StartingTraits.Default(a) }), a + ": no pick = the old default");
            }
        }

        [Test]
        public void ChosenTrait_IsApplied_AndEverythingElseIsUnchanged()
        {
            foreach (var a in Archetypes())
            {
                var baseline = CareerManager.NewCareer(new CareerOptions { Seed = 99, Archetype = a, Name = "Kid" });
                foreach (var t in StartingTraits.For(a))
                {
                    var cm = CareerManager.NewCareer(new CareerOptions { Seed = 99, Archetype = a, Name = "Kid", StartingTrait = t });
                    Assert.That(cm.Player.Traits, Is.EqualTo(new List<Trait> { t }), a + " picked " + t);
                    foreach (StatType st in Enum.GetValues(typeof(StatType)))
                        Assert.That(cm.Player.Stat(st), Is.EqualTo(baseline.Player.Stat(st)), "the pick changes no stats");
                    Assert.That(cm.World.Roster.Count, Is.EqualTo(baseline.World.Roster.Count), "the pick changes no world RNG");
                    Assert.That(cm.Offers.Count, Is.EqualTo(baseline.Offers.Count));
                }
            }
        }

        [Test]
        public void TraitNotOfferedToTheArchetype_FallsBackToDefault()
        {
            var cm = CareerManager.NewCareer(new CareerOptions { Seed = 5, Archetype = Archetype.Powerhouse, StartingTrait = Trait.RingGeneral });
            Assert.That(cm.Player.Traits, Is.EqualTo(new List<Trait> { Trait.IronWill }));
            cm = CareerManager.NewCareer(new CareerOptions { Seed = 5, Archetype = Archetype.HighFlyer, StartingTrait = Trait.MicWorker });
            Assert.That(cm.Player.Traits, Is.EqualTo(new List<Trait> { Trait.ComebackKid }));
        }

        [Test]
        public void TraitEnum_OldValuesKeepTheirStoredInts()
        {
            // Saves store traits as ints: new values are appended, never inserted.
            Assert.That((int)Trait.None, Is.EqualTo(0));
            Assert.That((int)Trait.ComebackKid, Is.EqualTo(1));
            Assert.That((int)Trait.IronWill, Is.EqualTo(4));
            Assert.That((int)Trait.Veteran, Is.EqualTo(6));
            Assert.That((int)Trait.Mentor, Is.EqualTo(7));
            Assert.That((int)Trait.RingGeneral, Is.EqualTo(9));
            foreach (var t in NewTraits) Assert.That((int)t, Is.GreaterThan((int)Trait.RingGeneral), t.ToString());
        }

        [Test]
        public void OldSave_LoadsUnchanged()
        {
            // A save made before the pick existed: Iron Will (4) + Old Lion (8) stored as ints.
            var cm = CareerManager.NewCareer(CareerTestUtil.Options(4242));
            for (int w = 0; w < 10; w++) cm.QuickWeek();
            cm.Save.Player.Traits = new List<Trait> { Trait.IronWill, Trait.OldLion };
            string json = CareerTestUtil.Json.Serialize(cm.Save);
            var loaded = CareerTestUtil.Json.Deserialize(json);
            Assert.That(loaded.Player.Traits, Is.EqualTo(new List<Trait> { Trait.IronWill, Trait.OldLion }));
            var resumed = CareerManager.Load(loaded, new CareerOptions { QualityOverride = (c, r) => CareerTestUtil.Stars(2.5) });
            Assert.That(resumed.Player.Traits, Is.EqualTo(new List<Trait> { Trait.IronWill, Trait.OldLion }));
            Assert.DoesNotThrow(() => { for (int w = 0; w < 5; w++) resumed.QuickWeek(); });
        }

        // ------------------------------------------------------------------ sim effects

        static Archetype HomeOf(Trait t)
        {
            foreach (var a in Archetypes()) if (StartingTraits.Offers(a, t)) return a;
            return Archetype.Powerhouse;
        }

        /// <summary>Mirror matches (same archetype, same stats), the trait on one side, sides alternated.</summary>
        static (double winRate, double firedShare) Measure(Trait t, int n, int tier)
        {
            var arch = HomeOf(t);
            int wins = 0, fired = 0;
            for (int i = 0; i < n; i++)
            {
                var a = WrestlerSnapshot.Uniform("A", 60, arch);
                var b = WrestlerSnapshot.Uniform("B", 60, arch);
                if (arch == Archetype.Technician) a.FinisherType = b.FinisherType = FinishType.Submission; // as career Technicians are
                bool swap = i % 2 == 1;
                (swap ? b : a).Traits.Add(t);
                var r = new MatchSimulator(MatchConfig.Singles(a, b, tier, 50000 + i)).RunToEnd();
                int holderTeam = swap ? 1 : 0;
                if (r.WinningTeam == holderTeam) wins++;
                if (r.Events.Any(e => e.Type == MatchEventType.TraitFired && e.Detail == t.ToString())) fired++;
            }
            return (wins / (double)n, fired / (double)n);
        }

        [Test]
        public void EachNewTrait_Fires_AndItsEdgeIsSmall()
        {
            const int n = 400;
            var (ironWin, _) = Measure(Trait.IronWill, n, 1);
            TestContext.WriteLine($"IronWill (reference): win {ironWin:P1}");
            foreach (var t in NewTraits)
            {
                var (win, firedShare) = Measure(t, n, 1);
                TestContext.WriteLine($"{t}: win {win:P1}, fired in {firedShare:P1} of matches");
                Assert.That(firedShare, Is.GreaterThan(0.25), t + " should fire in a good share of matches");
                Assert.That(win, Is.InRange(0.40, 0.65), t + " should help a little, never decide matches");
            }
        }

        [Test]
        public void EachNewTrait_ChangesTheMatch_AndMatchesWithoutItReplayExactly()
        {
            foreach (var t in NewTraits)
            {
                var arch = HomeOf(t);
                int changed = 0;
                for (int i = 0; i < 20; i++)
                {
                    MatchConfig Cfg(bool with)
                    {
                        var a = WrestlerSnapshot.Uniform("A", 60, arch);
                        var b = WrestlerSnapshot.Uniform("B", 60, arch);
                        if (arch == Archetype.Technician) a.FinisherType = b.FinisherType = FinishType.Submission;
                        if (with) a.Traits.Add(t);
                        return MatchConfig.Singles(a, b, 1, 70000 + i);
                    }
                    string Log(MatchResult r) => string.Join("\n", r.Events.Where(e => e.Type != MatchEventType.TraitFired).Select(e => e.ToString()));
                    string plain1 = Log(new MatchSimulator(Cfg(false)).RunToEnd()), plain2 = Log(new MatchSimulator(Cfg(false)).RunToEnd());
                    Assert.That(plain2, Is.EqualTo(plain1), "deterministic without the trait");
                    if (Log(new MatchSimulator(Cfg(true)).RunToEnd()) != plain1) changed++;
                }
                Assert.That(changed, Is.GreaterThan(0), t + " must have a real effect on the match");
            }
        }

        [Test]
        public void NewTraits_HaveCommentary()
        {
            var bank = new Ringside.Sim.Commentary.CommentaryBank(1);
            foreach (var t in NewTraits)
                Assert.That(bank.Composer.Count("trait." + t), Is.GreaterThanOrEqualTo(3), t.ToString());
        }
    }
}
