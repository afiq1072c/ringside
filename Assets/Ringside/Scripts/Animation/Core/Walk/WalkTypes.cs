using System.Collections.Generic;
using Ringside.Animation.Pixel;
using Ringside.Career;

namespace Ringside.Walk
{
    /// <summary>The places the player's wrestler can walk through.</summary>
    public enum WalkPlace { Gym, LockerRoom, Corridor }

    /// <summary>What stands at a spot, and so what happens there.</summary>
    public enum WalkSpotKind { Door, Weights, Ropes, Sparring, Coach, Bench, Physio, Promoter, Person, Poster, Curtain }

    /// <summary>Somewhere to stop and press the button.</summary>
    public sealed class WalkSpot
    {
        public WalkSpotKind Kind;
        /// <summary>Feet position in room pixels, and how far away it still works.</summary>
        public int X, Reach = 40;
        /// <summary>Prompt, e.g. "Lift weights".</summary>
        public string Label = "";
        /// <summary>Doors: where they lead and where the wrestler comes out.</summary>
        public WalkPlace To;
        public int ToX;
        /// <summary>People: who (see <see cref="WalkPerson.Id"/>).</summary>
        public string PersonId = "";
        /// <summary>Somebody here has something waiting: a mark over their head.</summary>
        public bool Alert;
    }

    /// <summary>Somebody standing in a room.</summary>
    public sealed class WalkPerson
    {
        /// <summary>The roster id, or "promoter", "coach", "physio", "sparring".</summary>
        public string Id = "", Name = "";
        public WalkPlace Place;
        public WalkSpotKind Kind = WalkSpotKind.Person;
        public int X;
        /// <summary>Small steps back from the walking line (0 = on it; people stand 6 to 10 px higher on the floor).</summary>
        public int Back = 7;
        public bool FacesRight;
        public string Pose = "idle";
        public PixelOutfit Outfit = PixelOutfit.Gear;
        /// <summary>For the look: the archetype of the wrestler. The screen turns name and archetype into <see cref="Look"/>.</summary>
        public Ringside.Sim.Archetype Archetype;
        public PixelLook Look;
        /// <summary>They have something to say this week.</summary>
        public bool Alert;
    }

    /// <summary>A room: 270 px high, wider than the 480 px picture.</summary>
    public sealed class WalkRoom
    {
        public WalkPlace Place;
        public string Name = "";
        public int Width;
        /// <summary>How far the feet may go.</summary>
        public int MinX, MaxX;
        /// <summary>Where the wrestler stands when nobody said otherwise.</summary>
        public int EntryX;
        /// <summary>Doors, equipment and the curtain. People add their own (<see cref="WalkState.Enter"/>).</summary>
        public readonly List<WalkSpot> Spots = new List<WalkSpot>();
        /// <summary>Where wrestlers and staff may stand, left to right.</summary>
        public int[] Standing = new int[0];
    }

    /// <summary>The fixed layout: art, walking and conversations all read the same numbers.</summary>
    public static class WalkRooms
    {
        public const int ViewWidth = 480, Height = 270;
        /// <summary>The walking line: where the player's feet are.</summary>
        public const int FeetY = PixelLargePainter.FeetY;

        public static WalkRoom Get(WalkPlace place) => place == WalkPlace.Gym ? Gym : place == WalkPlace.LockerRoom ? LockerRoom : Corridor;

        // weights | sparring mat | ropes | coach's corner | door to the locker room
        public static readonly WalkRoom Gym = Make(WalkPlace.Gym, "Gym", 1040, 60, 990, 880,
            new[] { 760 },
            new WalkSpot { Kind = WalkSpotKind.Weights, X = 170, Label = "Lift weights" },
            new WalkSpot { Kind = WalkSpotKind.Sparring, X = 390, Label = "Spar" },
            new WalkSpot { Kind = WalkSpotKind.Ropes, X = 590, Label = "Run the ropes" },
            new WalkSpot { Kind = WalkSpotKind.Coach, X = 760, Label = "Talk to the coach" },
            new WalkSpot { Kind = WalkSpotKind.Door, X = 950, Label = "Locker room", To = WalkPlace.LockerRoom, ToX = 90 });

        // door to the gym | bench | lockers with wrestlers in front | physio table | promoter | way out to the show (shut until show night)
        public static readonly WalkRoom LockerRoom = Make(WalkPlace.LockerRoom, "Locker room", 1200, 40, 1160, 90,
            new[] { 370, 500, 640, 770 },
            new WalkSpot { Kind = WalkSpotKind.Door, X = 80, Label = "Gym", To = WalkPlace.Gym, ToX = 940 },
            new WalkSpot { Kind = WalkSpotKind.Bench, X = 230, Label = "Sit down and rest" },
            new WalkSpot { Kind = WalkSpotKind.Physio, X = 910, Label = "Talk to the physio" },
            new WalkSpot { Kind = WalkSpotKind.Promoter, X = 1060, Label = "Talk to the promoter" });

        // the walk on show night: poster on the wall early on, the curtain at the end
        public static readonly WalkRoom Corridor = Make(WalkPlace.Corridor, "Backstage", 1440, 60, 1380, 90,
            new[] { 520, 900 },
            new WalkSpot { Kind = WalkSpotKind.Poster, X = 300, Label = "Look at the fight poster" },
            new WalkSpot { Kind = WalkSpotKind.Curtain, X = 1340, Reach = 60, Label = "Go through the curtain" });

        static WalkRoom Make(WalkPlace p, string name, int width, int min, int max, int entry, int[] standing, params WalkSpot[] spots)
        {
            var r = new WalkRoom { Place = p, Name = name, Width = width, MinX = min, MaxX = max, EntryX = entry, Standing = standing };
            r.Spots.AddRange(spots);
            return r;
        }
    }

    // ---------------------------------------------------------------------- conversations

    public enum WalkDo
    {
        /// <summary>Close the box.</summary>
        Leave,
        /// <summary>Spend the week: <see cref="WalkChoice.Action"/>.</summary>
        Act,
        HirePhysio, HireCoach,
        /// <summary>Say <see cref="WalkChoice.Next"/>.</summary>
        More,
    }

    public sealed class WalkChoice
    {
        public string Label = "";
        /// <summary>What it costs or gives, in small print.</summary>
        public string Detail = "";
        public bool Enabled = true;
        public WalkDo Do;
        public CareerAction Action;
        public WalkTalk Next;
    }

    /// <summary>One speech box: who speaks, what they say, what the player can answer.</summary>
    public sealed class WalkTalk
    {
        /// <summary>Empty when it is the narrator or a thing.</summary>
        public string Speaker = "";
        public string Text = "";
        public readonly List<WalkChoice> Choices = new List<WalkChoice>();
        /// <summary>Which choice the cursor starts on; Esc always leaves.</summary>
        public int Default;

        public WalkTalk Add(WalkChoice c) { Choices.Add(c); return this; }
    }
}
