using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Ringside.Walk;

namespace Ringside.Tests
{
    public class WalkStateTests
    {
        const float Dt = 1f / 60f;

        static WalkState Gym(int x, params WalkPerson[] people)
        {
            var s = new WalkState();
            s.Enter(WalkRooms.Gym, people, x);
            return s;
        }

        static void Steps(WalkState s, int count, float dir, bool run = false)
        {
            for (int i = 0; i < count; i++) s.Step(Dt, dir, run);
        }

        static WalkPerson Who(string id, WalkSpotKind kind, int x, bool alert = false) =>
            new WalkPerson { Id = id, Name = "Sam", Kind = kind, X = x, Alert = alert };

        [Test]
        public void Walk_And_Run_ReachSpeedQuickly_AndStopQuickly()
        {
            var s = Gym(300);
            Steps(s, 8, 1);
            Assert.AreEqual(WalkState.WalkSpeed, s.Speed, 0.1f);
            Assert.AreEqual("walk", s.Pose);
            Steps(s, 7, 0);
            Assert.IsFalse(s.Moving);
            Assert.AreEqual("idle", s.Pose);
            Steps(s, 8, 1, true);
            Assert.AreEqual(WalkState.RunSpeed, s.Speed, 0.1f);
            Assert.AreEqual("run", s.Pose);
        }

        [Test]
        public void Turning_IsInstant()
        {
            var s = Gym(300);
            Steps(s, 20, 1);
            float x = s.X;
            s.Step(Dt, -1, false);
            Assert.IsFalse(s.FacingRight);
            Assert.Less(s.X, x);
        }

        [Test]
        public void Walking_StopsAtTheWalls()
        {
            var s = Gym(100);
            Steps(s, 120, -1, true);
            Assert.AreEqual(WalkRooms.Gym.MinX, s.X);
            Assert.IsFalse(s.Moving);
            Assert.AreEqual(0, s.CameraX);
            Steps(s, 600, 1, true);
            Assert.AreEqual(WalkRooms.Gym.MaxX, s.X);
            Assert.AreEqual(WalkRooms.Gym.Width - WalkRooms.ViewWidth, s.CameraX);
        }

        [Test]
        public void WalkCycle_AdvancesWithTheGroundCovered()
        {
            foreach (bool run in new[] { false, true })
            {
                var s = Gym(100);
                Steps(s, 10, 1, run);
                float x = s.X;
                long held = s.Held;
                Steps(s, 30, 1, run);
                float perFrame = run ? WalkState.RunFramePx : WalkState.WalkFramePx;
                Assert.AreEqual((s.X - x) / perFrame, (s.Held - held) / (run ? 5f : 10f), 0.25f);
            }
        }

        /// <summary>At a steady pace the sprite's place on screen only ever eases one way, a pixel at a time.</summary>
        [Test]
        public void Camera_DoesNotJitterTheSprite()
        {
            foreach (float dt in new[] { 1f / 30f, 1f / 60f, 1f / 144f, 0.0171f })
            foreach (bool run in new[] { false, true })
            {
                var s = new WalkState();
                s.Enter(WalkRooms.Corridor, null, 600, false); // turning round, so the view has to ease across
                int Screen() => (int)Math.Round((double)s.X) - s.CameraX;
                for (int i = 0; i < 30; i++) s.Step(dt, 1, run);
                int last = Screen(), camera = s.CameraX;
                while (s.X < 1000)
                {
                    s.Step(dt, 1, run);
                    Assert.LessOrEqual(Screen(), last, "screen column goes back and forth");
                    Assert.LessOrEqual(last - Screen(), (int)Math.Ceiling(60 * dt), "eases across");
                    Assert.GreaterOrEqual(s.CameraX, camera, "background scrolls backwards");
                    last = Screen(); camera = s.CameraX;
                }
                Assert.Less(last, WalkRooms.ViewWidth / 2, "looks ahead");
                if (run) continue; // a run can get there before the view has finished easing
                s.Step(dt, 1, run);
                Assert.AreEqual(last, Screen(), "once across it stays put");
            }
        }

        [Test]
        public void Near_IsTheClosestSpotInReach_AndNullWhileActing()
        {
            var s = Gym(170);
            Assert.AreEqual(WalkSpotKind.Weights, s.Near.Kind);
            Assert.AreEqual(WalkSpotKind.Weights, Gym(210).Near.Kind);
            Assert.IsNull(Gym(211).Near);
            Assert.AreEqual(WalkSpotKind.Sparring, s.SpotAt(380).Kind);
            Assert.IsNull(s.SpotAt(280));
            s.Act = true;
            Assert.IsNull(s.Near);
        }

        [Test]
        public void TalkingPeople_StandABodyApart()
        {
            var s = Gym(760, Who("coach", WalkSpotKind.Coach, 0));
            Assert.That(s.Stands[0] - s.Near.X, Is.GreaterThanOrEqualTo(84));
            Assert.IsNotNull(s.SpotAt(s.Stands[0]), "a click on the coach must reach them");
        }

        [Test]
        public void Mark_PutsNewsOnTheLocker_AndLeavesTheSharedRoomAlone()
        {
            var s = new WalkState();
            s.Enter(WalkRooms.LockerRoom, null, 210);
            s.Mark(WalkSpotKind.Locker, true);
            Assert.IsTrue(s.SpotAt(210).Alert);
            Assert.IsFalse(WalkRooms.LockerRoom.Spots.Find(p => p.Kind == WalkSpotKind.Locker).Alert);
            s.Mark(WalkSpotKind.Locker, false);
            Assert.IsFalse(s.SpotAt(210).Alert);
        }

        [Test]
        public void People_OfAFixedKind_AreThatSpot_AndOthersAddOne()
        {
            int fixedSpots = WalkRooms.Gym.Spots.Count;
            var s = Gym(760, Who("coach", WalkSpotKind.Coach, 0, true), Who("kade", WalkSpotKind.Person, 270, true));
            Assert.AreEqual(2, s.People.Count);
            Assert.AreEqual("coach", s.Near.PersonId);
            Assert.AreEqual("Talk to the coach", s.Near.Label);
            Assert.IsTrue(s.Near.Alert);
            var added = s.SpotAt(270);
            Assert.AreEqual(WalkSpotKind.Person, added.Kind);
            Assert.AreEqual("Talk to Sam", added.Label);
            Assert.AreEqual("kade", added.PersonId);
            Assert.IsTrue(added.Alert);

            Assert.AreEqual(fixedSpots, WalkRooms.Gym.Spots.Count, "the shared room was changed");
            var coach = WalkRooms.Gym.Spots.Find(p => p.Kind == WalkSpotKind.Coach);
            Assert.AreEqual("", coach.PersonId);
            Assert.IsFalse(coach.Alert);

            float x = s.X;
            s.SetPeople(null);
            Assert.AreEqual(x, s.X);
            Assert.AreEqual("", s.Near.PersonId);
            Assert.IsNull(s.SpotAt(270));
        }

        [Test]
        public void WalkTo_StopsExactlyThere_RunningWhenFar()
        {
            var s = Gym(100);
            s.WalkTo(250);
            float top = 0;
            for (int i = 0; i < 300 && !s.Arrived; i++) { s.Step(Dt, 0, false); top = Math.Max(top, s.Speed); }
            Assert.IsTrue(s.Arrived);
            Assert.AreEqual(250f, s.X);
            Assert.LessOrEqual(top, WalkState.WalkSpeed);

            s.WalkTo(900);
            top = 0;
            for (int i = 0; i < 300 && !s.Arrived; i++) { s.Step(Dt, 0, false); top = Math.Max(top, s.Speed); }
            Assert.AreEqual(900f, s.X);
            Assert.Greater(top, WalkState.WalkSpeed);
            Steps(s, 5, 0);
            Assert.IsTrue(s.Arrived);
            s.Step(Dt, -1, false);
            Assert.IsFalse(s.Arrived);
        }

        [Test]
        public void WalkTo_IsCancelledByTheKeys()
        {
            var s = Gym(300);
            s.WalkTo(900);
            Steps(s, 10, 0);
            s.Step(Dt, -1, false);
            Steps(s, 120, 0);
            Assert.IsFalse(s.Arrived);
            Assert.Less(s.X, 400);
        }

        [Test]
        public void Act_BlocksWalking_UntilDone()
        {
            var s = Gym(170);
            var act = WalkAct.Begin(WalkSpotKind.Weights, 5f);
            s.Act = true;
            s.WalkTo(500);
            Steps(s, 30, 1);
            Assert.AreEqual(170f, s.X);
            Assert.IsFalse(s.Moving);
            Assert.IsFalse(act.Done(5f + act.Length - 0.01f));
            Assert.IsTrue(act.Done(5f + act.Length + 0.01f));
            s.Act = false;
            Steps(s, 30, 1);
            Assert.Greater(s.X, 170f);
        }

        [Test]
        public void EveryRoom_IsPainted_AtEveryLevel()
        {
            foreach (WalkPlace place in System.Enum.GetValues(typeof(WalkPlace)))
                for (int tier = 0; tier <= Balance.MaxTier; tier++)
                {
                    var room = WalkScenery.Room(place, tier);
                    Assert.AreEqual(WalkRooms.Get(place).Width, room.Width);
                    Assert.AreEqual(WalkRooms.Height, room.Height);
                    Assert.AreEqual(room.Width * room.Height, room.CountOpaque(), place + " " + tier);
                }
        }

        [Test]
        public void Keepsakes_ArePainted_InTheCaseAndTheLocker()
        {
            var own = new WalkKeepsakes { Belt = 4, SecondBelt = 1, Cups = 9, FiveStars = true, HundredMatches = true, OldFriend = true, Champion = true, TagChampion = true, Injured = true, Pictures = 3 };
            foreach (var place in new[] { WalkPlace.LockerRoom, WalkPlace.Office })
                for (int tier = 0; tier <= Balance.MaxTier; tier++)
                {
                    var with = WalkScenery.Room(place, tier, own); var without = WalkScenery.Room(place, tier);
                    Assert.AreEqual(with.Width * with.Height, with.CountOpaque());
                    Assert.IsFalse(with.Pixels.SequenceEqual(without.Pixels), place + " " + tier);
                }
        }

        [Test]
        public void Spots_AreTheRoomsOwn_AndThePeoples()
        {
            var s = Gym(760, Who("coach", WalkSpotKind.Coach, 0), Who("kade", WalkSpotKind.Person, 270));
            Assert.AreEqual(WalkRooms.Gym.Spots.Count + 1, s.Spots.Count);
            Assert.AreEqual("coach", s.Spots.Single(p => p.Kind == WalkSpotKind.Coach).PersonId);
            Assert.AreEqual(270, s.Spots.Single(p => p.PersonId == "kade").X);
            s.SetPeople(null);
            Assert.AreEqual(WalkRooms.Gym.Spots.Count, s.Spots.Count);
        }

        static readonly WalkRoom[] Indoors = { WalkRooms.Gym, WalkRooms.LockerRoom, WalkRooms.Office };

        [Test]
        public void Doors_LeadBackAndForth_AndLandInFrontOfTheDoorBack()
        {
            Assert.IsTrue(WalkRooms.Office.Spots.Any(p => p.Kind == WalkSpotKind.Door && p.To == WalkPlace.LockerRoom));
            foreach (var room in Indoors)
                foreach (var door in room.Spots.Where(p => p.Kind == WalkSpotKind.Door))
                {
                    var back = WalkRooms.Get(door.To).Spots.Single(p => p.Kind == WalkSpotKind.Door && p.To == room.Place);
                    var s = new WalkState();
                    s.Enter(WalkRooms.Get(door.To), null, door.ToX);
                    Assert.AreSame(s.Spots.Single(p => p.Kind == WalkSpotKind.Door && p.To == room.Place), s.Near, room.Name + " to " + door.To);
                    Assert.AreEqual(back.X, s.Near.X);
                    Assert.That(s.CameraX, Is.InRange(0, s.Room.Width - WalkRooms.ViewWidth));
                }
        }

        [Test]
        public void ComingIntoARoom_NobodyStandsOnTheDoorstep()
        {
            var staff = new[] { WalkSpotKind.Sparring, WalkSpotKind.Coach, WalkSpotKind.Physio, WalkSpotKind.Promoter };
            foreach (var room in Indoors)
            {
                var arrivals = new List<int> { room.EntryX };
                foreach (var other in Indoors)
                    foreach (var door in other.Spots)
                        if (door.Kind == WalkSpotKind.Door && door.To == room.Place) arrivals.Add(door.ToX);
                var people = room.Spots.Where(p => staff.Contains(p.Kind))
                    .Select(p => new WalkPerson { Id = p.Kind.ToString(), Name = "x", Kind = p.Kind, X = p.X }).ToList();
                // The coach's place in the gym is a standing place too.
                foreach (int x in room.Standing.Where(x => room.Spots.All(p => p.X != x))) people.Add(Who("w" + x, WalkSpotKind.Person, x));
                foreach (int x in arrivals)
                {
                    var state = new WalkState();
                    state.Enter(room, people, x);
                    foreach (int stand in state.Stands) Assert.That(System.Math.Abs(stand - x), Is.GreaterThanOrEqualTo(64), room.Name + " from " + x);
                }
            }
        }

        [Test]
        public void TheCoachStepsAside_ForTheSchool()
        {
            var s = new WalkState();
            var coach = new WalkPerson { Id = "coach", Name = "The coach", Kind = WalkSpotKind.Coach, X = 760, OnTheLeft = true };
            s.Enter(WalkRooms.Gym, new[] { coach }, 760);
            Assert.That(s.Stands[0], Is.LessThanOrEqualTo(760 - 84));
            Assert.That(s.Near.Kind, Is.EqualTo(WalkSpotKind.Coach));
            s.Face(s.Near);
            Assert.That(s.FacingRight, Is.False);
            // At the ropes and at the sparring mat there is still room for everybody.
            Assert.That(s.Stands[0] - 590, Is.GreaterThanOrEqualTo(64));
        }

        [Test]
        public void PeopleInTheLockerRoom_HaveRoomBetweenThem()
        {
            var r = WalkRooms.LockerRoom;
            for (int i = 1; i < r.Standing.Length; i++) Assert.GreaterOrEqual(r.Standing[i] - r.Standing[i - 1], 150);
        }
    }
}
