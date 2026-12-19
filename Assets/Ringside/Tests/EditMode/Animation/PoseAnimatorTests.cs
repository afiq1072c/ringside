using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using Ringside.Animation;
using Ringside.Sim;

namespace Ringside.Tests.Animation
{
    /// <summary>Spec: after N frames pose fully applied; hitFrame fires impact exactly once; hit-stop freezes configured frames; selling triggers on defender.</summary>
    public class PoseAnimatorTests
    {
        static AnimationDatabase Db => AnimationDatabase.Default();

        [Test]
        public void AfterKeyframeFrames_PoseIsFullyApplied()
        {
            var lib = Db.For(Archetype.Powerhouse);
            var anim = new PoseAnimatorCore(lib);
            var seq = new MoveSequence { Name = "test" }.Add(PoseNames.Strike, 7, EaseType.EaseInOut);
            anim.Play(seq);
            for (int i = 0; i < 6; i++) anim.Advance();
            Assert.That(anim.BasePose.Approximately(lib.Get(PoseNames.Strike)), Is.False, "not there one frame early");
            anim.Advance();
            Assert.That(anim.BasePose.Approximately(lib.Get(PoseNames.Strike)), Is.True, "100% applied after 7 frames");
            Assert.That(anim.IsPlaying, Is.False);
        }

        [Test]
        public void EveryMove_EndsExactlyOnItsLastPose([Values] Archetype archetype)
        {
            var db = Db; var lib = db.For(archetype);
            foreach (var move in db.Moves.Moves)
            {
                var anim = new PoseAnimatorCore(lib);
                anim.Play(move);
                for (int i = 0; i < move.TotalFrames; i++) anim.Advance();
                var last = move.Keys[move.Keys.Count - 1].PoseName;
                Assert.That(anim.BasePose.Approximately(lib.Get(last)), Is.True, move.Name);
            }
        }

        [Test]
        public void HitFrame_FiresImpactExactlyOnce_OnTheHitFrame()
        {
            var db = Db;
            var anim = new PoseAnimatorCore(db.For(Archetype.Showman));
            var clothesline = db.Moves.Move("Clothesline");
            var firedAt = new List<int>();
            anim.Impact += a => firedAt.Add(a.SequenceFrame);
            anim.Play(clothesline);
            for (int i = 0; i < clothesline.TotalFrames + 30; i++) anim.Advance();
            Assert.That(firedAt, Is.EqualTo(new[] { 11 }), "Clothesline = windup 10f + 1f contact -> hit on frame 11, once");
        }

        [Test]
        public void Replaying_ReArmsTheImpact()
        {
            var db = Db;
            var anim = new PoseAnimatorCore(db.For(Archetype.Technician));
            int count = 0;
            anim.Impact += _ => count++;
            var punch = db.Moves.Move("Punch");
            for (int r = 0; r < 3; r++) { anim.Play(punch); for (int i = 0; i < punch.TotalFrames; i++) anim.Advance(); }
            Assert.That(count, Is.EqualTo(3));
        }

        [Test]
        public void HitStop_FreezesTheStageForTheConfiguredFrames()
        {
            var db = Db;
            var stage = new AnimationStage();
            var atk = new PoseAnimatorCore(db.For(Archetype.Powerhouse), "A");
            var def = new PoseAnimatorCore(db.For(Archetype.HighFlyer), "B");
            var move = db.Moves.Move("Slam");
            int impacts = 0;
            stage.OnImpact += _ => impacts++;
            stage.PlayExchange(atk, def, move, db.Moves.Sell(move.Sell), landed: true, hitStopFrames: Balance.HitStopFrames);

            for (int i = 0; i < move.HitFrame; i++) Assert.That(stage.Step(), Is.True);
            Assert.That(impacts, Is.EqualTo(1));
            Assert.That(stage.HitStopLeft, Is.EqualTo(Balance.HitStopFrames));

            var atkFrozen = atk.BasePose.Clone(); var defFrozen = def.BasePose.Clone();
            Assert.That(defFrozen.Approximately(def.Library.Get(PoseNames.HitReact)), Is.True, "defender snaps into the hurt pose on contact");
            int atkFrame = atk.SequenceFrame;
            bool shook = false;
            for (int i = 0; i < Balance.HitStopFrames; i++)
            {
                Assert.That(stage.Step(), Is.False, "frame " + i + " is eaten by hit-stop");
                Assert.That(atk.SequenceFrame, Is.EqualTo(atkFrame));
                Assert.That(atk.BasePose.Approximately(atkFrozen) && def.BasePose.Approximately(defFrozen), Is.True);
                shook |= def.ShakeOffset != 0f;
                Assert.That(atk.ShakeOffset, Is.Zero, "only the defender shakes");
            }
            Assert.That(shook, Is.True, "defender jitters during hit-stop");
            Assert.That(def.ShakeOffset, Is.Zero, "shake ends with the freeze");
            Assert.That(stage.Step(), Is.True, "moves again after the freeze");
            Assert.That(atk.SequenceFrame, Is.EqualTo(atkFrame + 1));
            Assert.That(Balance.HitStopFrames, Is.InRange(5, 14));
        }

        [Test]
        public void Selling_TriggersOnDefender_AtAttackersHitFrame()
        {
            var db = Db;
            var stage = new AnimationStage();
            var atk = new PoseAnimatorCore(db.For(Archetype.Powerhouse), "A");
            var def = new PoseAnimatorCore(db.For(Archetype.Technician), "B");
            var move = db.Moves.Move("Clothesline");
            var sell = db.Moves.Sell(move.Sell);
            Assert.That(sell, Is.Not.Null);
            stage.PlayExchange(atk, def, move, sell, landed: true);

            for (int i = 0; i < move.HitFrame - 1; i++) { stage.Step(); Assert.That(def.IsPlaying, Is.False, "no sell before the hit"); }
            stage.Step();
            Assert.That(def.Current, Is.SameAs(sell), "sell starts on the hit frame");
            Assert.That(sell.Keys[0].PoseName, Is.EqualTo(PoseNames.HitReact), "recoil first");
        }

        [Test]
        public void Whiff_DoesNotSellOrHitStop()
        {
            var db = Db;
            var stage = new AnimationStage();
            var atk = new PoseAnimatorCore(db.For(Archetype.Powerhouse));
            var def = new PoseAnimatorCore(db.For(Archetype.Technician));
            var move = db.Moves.Move("Kick");
            stage.PlayExchange(atk, def, move, db.Moves.Sell(move.Sell), landed: false);
            for (int i = 0; i < move.HitFrame; i++) stage.Step();
            Assert.That(def.IsPlaying, Is.False);
            Assert.That(stage.HitStopLeft, Is.Zero);
        }

        [Test]
        public void SellingSequences_RecoilStaggerRecover()
        {
            var moves = Db.Moves;
            foreach (var name in new[] { SellNames.Light, SellNames.Medium, SellNames.Heavy, SellNames.Knockdown })
            {
                var s = moves.Sell(name);
                Assert.That(s, Is.Not.Null, name);
                Assert.That(s.Keys[0].PoseName, Is.EqualTo(PoseNames.HitReact), name + " recoils first");
                Assert.That(s.Keys[s.Keys.Count - 1].PoseName, Is.EqualTo(PoseNames.Idle), name + " recovers to idle");
                Assert.That(s.HasHit, Is.False);
            }
        }

        [Test]
        public void SnapKeys_JumpToThePoseAndHold_WhileTheLungeSlides()
        {
            var db = Db;
            var anim = new PoseAnimatorCore(db.For(Archetype.Powerhouse));
            var move = db.Moves.Move("Clothesline");
            var windup = anim.Library.Get(PoseNames.Windup);
            anim.Play(move);
            anim.Advance();
            Assert.That(anim.BasePose.Approximately(windup), Is.True, "first frame already shows the windup pose (no tween)");
            float x1 = anim.RootX;
            for (int i = 0; i < 4; i++) anim.Advance();
            Assert.That(anim.BasePose.Approximately(windup), Is.True, "pose is held");
            Assert.That(anim.RootX, Is.GreaterThan(x1), "root travel keeps sliding");
            Assert.That(anim.RootX, Is.LessThan(move.Keys[0].Lunge));
            foreach (var m in new[] { "Punch", "Kick", "Clothesline", "Grapple", "Slam", "Dropkick", "Taunt", "Finisher" })
                foreach (var k in db.Moves.Move(m).Keys) Assert.That(k.Ease, Is.EqualTo(EaseType.Snap), m + " uses snap keys");
        }

        [Test]
        public void EmbeddedDefaults_CoverEveryArchetypeAndRequiredPose()
        {
            var db = Db;
            foreach (Archetype a in Enum.GetValues(typeof(Archetype)))
                foreach (var n in PoseNames.Required)
                    Assert.That(db.For(a).Has(n), Is.True, a + "/" + n);
        }

        // ------------------------------------------------------------ data vs MoveCatalog

        [Test]
        public void EmbeddedMoveHitFrames_MatchMoveCatalog() => AssertHitFramesMatch(MoveLibrary.FromJson(DefaultAnimationData.Moves), "embedded");

        [Test]
        public void JsonMoveHitFrames_MatchMoveCatalog()
        {
            string path = FindAsset("Assets/Ringside/Resources/Ringside/Moves/moves.json");
            Assert.That(path, Is.Not.Null, "moves.json not found");
            AssertHitFramesMatch(MoveLibrary.FromJson(File.ReadAllText(path)), "moves.json");
        }

        [Test]
        public void JsonPoseLibraries_ParseAndHaveRequiredPoses()
        {
            foreach (Archetype a in Enum.GetValues(typeof(Archetype)))
            {
                string path = FindAsset("Assets/Ringside/Resources/Ringside/Poses/" + a + ".json");
                Assert.That(path, Is.Not.Null, a + ".json not found");
                var lib = PoseLibrary.FromJson(File.ReadAllText(path));
                foreach (var n in PoseNames.Required) Assert.That(lib.Has(n), Is.True, a + "/" + n);
            }
        }

        [Test]
        public void BrokenJson_FallsBackToDefaults()
        {
            var errors = new List<string>();
            var db = AnimationDatabase.Load(_ => "{ not json", "[oops", errors);
            Assert.That(errors.Count, Is.EqualTo(5));
            Assert.That(db.Moves.Move("Clothesline").HitFrame, Is.EqualTo(MoveCatalog.Clothesline.HitFrame));
            Assert.That(db.For(Archetype.HighFlyer).Has(PoseNames.Down), Is.True);
        }

        [Test]
        public void MiniJson_ParsesValues()
        {
            var o = MiniJson.Obj(MiniJson.Parse("{ \"a\": [1, -2.5e1, true, null, \"x\\\"y\"], // c\n \"b\": {} }"));
            var a = MiniJson.Arr(o["a"]);
            Assert.That(a[0], Is.EqualTo(1.0)); Assert.That(a[1], Is.EqualTo(-25.0));
            Assert.That(a[2], Is.EqualTo(true)); Assert.That(a[3], Is.Null); Assert.That(a[4], Is.EqualTo("x\"y"));
            Assert.Throws<FormatException>(() => MiniJson.Parse("{\"a\":}"));
        }

        static void AssertHitFramesMatch(MoveLibrary lib, string label)
        {
            foreach (var def in MoveCatalog.All)
            {
                Assert.That(lib.HasMove(def.Name), Is.True, label + " is missing " + def.Name);
                Assert.That(lib.Move(def.Name).HitFrame, Is.EqualTo(def.HitFrame), label + ": " + def.Name + " hitFrame");
            }
            foreach (var def in OutsideCatalog.All)
            {
                Assert.That(lib.HasMove(def.Name), Is.True, label + " is missing outside move " + def.Name);
                Assert.That(lib.Move(def.Name).HitFrame, Is.EqualTo(def.HitFrame), label + ": " + def.Name + " hitFrame");
            }
            foreach (var m in lib.Moves)
            {
                var def = MoveCatalog.ByName(m.Name) ?? OutsideCatalog.ByName(m.Name);
                if (def != null) Assert.That(m.HitFrame, Is.EqualTo(def.HitFrame), label + ": " + m.Name);
            }
        }

        /// <summary>Walks up from the test/working directory to the project root (works in Unity and dotnet test).</summary>
        static string FindAsset(string relative)
        {
            foreach (var start in new[] { Directory.GetCurrentDirectory(), TestContext.CurrentContext.TestDirectory, AppContext.BaseDirectory })
            {
                var dir = new DirectoryInfo(start);
                while (dir != null)
                {
                    var p = Path.Combine(dir.FullName, relative);
                    if (File.Exists(p)) return p;
                    dir = dir.Parent;
                }
            }
            return null;
        }
    }
}
