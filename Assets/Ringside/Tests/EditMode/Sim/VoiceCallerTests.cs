using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Ringside.Sim;
using Ringside.Sim.Commentary;

namespace Ringside.Tests
{
    public class VoiceCallerTests
    {
        static VoiceCaller Caller(int seed = 7) => new VoiceCaller(seed, _ => 1.0) { Roll = () => 0.0 };

        static List<MatchEvent> Tick(params MatchEvent[] e) => new List<MatchEvent>(e);
        static MatchEvent Ev(MatchEventType t, int actor = 0, int target = 2, string move = "", bool hit = true, string detail = "", double value = 0) =>
            new MatchEvent { Type = t, Actor = actor, Target = target, MoveName = move, Hit = hit, Detail = detail, Value = value };
        static MatchEvent SlamHit() => Ev(MatchEventType.Interaction, move: MoveCatalog.Slam.Name);

        [Test]
        public void Every_pool_clip_exists_in_resources()
        {
            string dir = Path.Combine(TestContext.CurrentContext.TestDirectory, "../../../../../Assets/Ringside/Resources/Ringside/Voice");
            if (!Directory.Exists(dir)) dir = "Assets/Ringside/Resources/Ringside/Voice"; // Unity's Test Runner runs from the project root
            Assume.That(Directory.Exists(dir), "voice folder not found from " + TestContext.CurrentContext.TestDirectory);
            foreach (var clip in VoiceCaller.AllClips)
                Assert.IsTrue(File.Exists(Path.Combine(dir, clip + ".ogg")), clip);
        }

        [Test]
        public void Every_moment_but_none_has_a_pool()
        {
            foreach (VoiceMoment m in System.Enum.GetValues(typeof(VoiceMoment)))
                if (m != VoiceMoment.None) Assert.IsNotEmpty(VoiceCaller.PoolOf(m), m.ToString());
        }

        [Test]
        public void Ordinary_moments_respect_the_cooldown()
        {
            var v = Caller();
            Assert.IsNotNull(v.OnEvents(Tick(SlamHit()), 0, 0, 1f));
            // Busy (1 s clip + delay), then the cooldown after it ends.
            Assert.IsNull(v.OnEvents(Tick(Ev(MatchEventType.Reversal)), 0, 1.0, 1f));
            Assert.IsNull(v.OnEvents(Tick(Ev(MatchEventType.Reversal)), 0, 1.5 + Balance.VoiceCooldownSeconds - 0.2, 1f));
            Assert.IsNotNull(v.OnEvents(Tick(Ev(MatchEventType.Reversal)), 0, 1.5 + Balance.VoiceCooldownSeconds + 0.2, 1f));
        }

        [Test]
        public void The_same_moment_is_not_repeated_soon()
        {
            var v = Caller();
            Assert.IsNotNull(v.OnEvents(Tick(SlamHit()), 0, 0, 1f));
            Assert.IsNull(v.OnEvents(Tick(SlamHit()), 0, Balance.VoiceSameMomentSeconds - 1, 1f));
            Assert.IsNotNull(v.OnEvents(Tick(SlamHit()), 0, Balance.VoiceSameMomentSeconds + 3, 1f));
        }

        [Test]
        public void Key_moments_cut_in_over_ordinary_calls_but_not_over_bigger_ones()
        {
            var v = Caller();
            Assert.IsNotNull(v.OnEvents(Tick(SlamHit()), 0, 0, 1f));
            var kick = v.OnEvents(Tick(Ev(MatchEventType.NearFall), Ev(MatchEventType.Kickout, actor: 2, target: 0)), 0, 0.6, 1f);
            Assert.IsNotNull(kick, "a near-fall pre-empts a slam call");
            Assert.AreEqual(VoiceTier.Key, kick.Tier);
            // A hot tag (lower than a near-fall) waits; the finish (higher) cuts in.
            Assert.IsNull(v.OnEvents(Tick(Ev(MatchEventType.HotTag)), 0, 1.0, 1f));
            var pin = v.OnEvents(Tick(Ev(MatchEventType.Pin)), 0, 1.2, 1f);
            Assert.IsNotNull(pin);
            Assert.That(pin.Moment == VoiceMoment.PinCount || pin.Moment == VoiceMoment.PinWin);
        }

        [Test]
        public void Speed_filters_tiers()
        {
            var minor = Tick(SlamHit());
            var big = Tick(Ev(MatchEventType.Dive));
            var key = Tick(Ev(MatchEventType.Finisher, move: MoveCatalog.FinisherMoveId));
            Assert.IsNull(Caller().OnEvents(minor, 0, 0, 2f), "2x: no minor calls");
            Assert.IsNotNull(Caller().OnEvents(big, 0, 0, 2f), "2x: big calls");
            Assert.IsNull(Caller().OnEvents(big, 0, 0, 3f), "3x: no big calls");
            Assert.IsNotNull(Caller().OnEvents(key, 0, 0, 3f), "3x: key calls");
        }

        [Test]
        public void Delays_scale_with_the_speed()
        {
            var a = new VoiceCaller(3, _ => 1.0) { Roll = () => 0.0 };
            var b = new VoiceCaller(3, _ => 1.0) { Roll = () => 0.0 };
            var one = a.OnEvents(Tick(Ev(MatchEventType.HotTag)), 0, 0, 1f);
            var three = b.OnEvents(Tick(Ev(MatchEventType.HotTag)), 0, 0, 3f);
            Assert.AreEqual(one.Delay / 3.0, three.Delay, 1e-9);
        }

        [Test]
        public void A_follow_up_never_overlaps_the_first_clip()
        {
            for (int seed = 0; seed < 40; seed++)
            {
                var v = new VoiceCaller(seed, _ => 1.4) { Roll = () => 0.0 };
                var c = v.OnEvents(Tick(Ev(MatchEventType.NearFall), Ev(MatchEventType.Kickout)), 0, 0, 1f);
                Assert.IsNotNull(c);
                if (c.Next != null) Assert.GreaterOrEqual(c.Next.Delay, c.Delay + 1.4);
            }
        }

        [Test]
        public void Variants_do_not_repeat_back_to_back()
        {
            var v = Caller(11);
            string prev = null;
            for (int i = 0; i < 30; i++)
            {
                var c = v.OnEvents(Tick(Ev(MatchEventType.HotTag)), 0, i * 100.0, 1f);
                Assert.IsNotNull(c);
                Assert.AreNotEqual(prev, c.Clip);
                prev = c.Clip;
            }
        }

        [Test]
        public void Title_finish_names_the_new_or_retaining_champion()
        {
            var challengerWins = new VoiceCaller(1, _ => 1.0) { IsTitle = true, ChampionTeam = 1, Roll = () => 0.0 };
            var c = challengerWins.OnEvents(Tick(Ev(MatchEventType.Pin, actor: 0, target: 2)), 0, 0, 1f);
            Assert.AreEqual(VoiceMoment.NewChampion, c.Next.Moment);

            var champWins = new VoiceCaller(1, _ => 1.0) { IsTitle = true, ChampionTeam = 1, Roll = () => 0.0 };
            c = champWins.OnEvents(Tick(Ev(MatchEventType.Pin, actor: 2, target: 0)), 0, 0, 1f);
            Assert.AreEqual(VoiceMoment.Retain, c.Next.Moment);

            var sub = new VoiceCaller(1, _ => 1.0) { IsTitle = true, ChampionTeam = -1, Roll = () => 0.0 };
            c = sub.OnEvents(Tick(Ev(MatchEventType.Submission, actor: 2, target: 0)), 0, 0, 1f);
            Assert.AreEqual(VoiceMoment.Hold, c.Moment);
            Assert.AreEqual(VoiceMoment.SubmissionWin, c.Next.Moment);
            Assert.AreEqual(VoiceMoment.NewChampion, c.Next.Next.Moment);

            var plain = Caller();
            c = plain.OnEvents(Tick(Ev(MatchEventType.Pin)), 0, 0, 1f);
            Assert.IsNull(c.Next, "no title call outside title matches");
        }

        [Test]
        public void Bell_in_a_title_match_adds_the_gold_line()
        {
            var v = new VoiceCaller(5, _ => 1.0) { IsTitle = true };
            var c = v.Bell(0);
            Assert.AreEqual(VoiceMoment.Bell, c.Moment);
            Assert.AreEqual(VoiceMoment.TitleOnTheLine, c.Next.Moment);
            Assert.IsNull(Caller().Bell(0).Next);
        }

        [Test]
        public void Stop_frees_the_voice()
        {
            var v = Caller();
            v.OnEvents(Tick(Ev(MatchEventType.Finisher, move: MoveCatalog.FinisherMoveId)), 0, 0, 1f);
            Assert.IsTrue(v.IsBusy(0.5));
            v.Stop();
            Assert.IsFalse(v.IsBusy(0.5));
        }

        [Test]
        public void A_whole_match_is_called_sparsely_and_the_finish_is_always_called()
        {
            for (int seed = 1; seed <= 20; seed++)
            {
                var a = WrestlerSnapshot.Uniform("Hero", 60); var b = WrestlerSnapshot.Uniform("Villain", 60, Archetype.HighFlyer);
                var sim = new MatchSimulator(MatchConfig.Singles(a, b, 1, seed));
                var buf = new List<MatchEvent>();
                sim.OnEvent += e => buf.Add(e);
                var v = new VoiceCaller(seed, _ => 1.5);
                double t = 0; int calls = 0, ticks = 0; VoiceCall last = null;
                while (!sim.IsOver)
                {
                    buf.Clear(); sim.Step(); ticks++;
                    var c = v.OnEvents(buf, sim.CurrentCrowd, t, 1f);
                    if (c != null) { calls++; last = c; }
                    t += 1.6; // roughly one tick on screen at 1x
                }
                Assert.Less(calls, ticks * 0.6, "seed " + seed + ": the voice must not call most ticks");
                Assert.IsNotNull(last, "seed " + seed);
                Assert.That(last.Moment == VoiceMoment.PinCount || last.Moment == VoiceMoment.PinWin || last.Moment == VoiceMoment.Hold,
                    "seed " + seed + ": last call was " + last);
            }
        }
    }
}
