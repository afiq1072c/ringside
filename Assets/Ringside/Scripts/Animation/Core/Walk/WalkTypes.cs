using System.Collections.Generic;
using Ringside.Animation.Pixel;
using Ringside.Career;

namespace Ringside.Walk
{
    /// <summary>The places the player's wrestler can walk through.</summary>
    public enum WalkPlace { Gym, LockerRoom, Corridor, Office }

    /// <summary>The books and boards that open full screen from something standing in a room.</summary>
    public enum WalkPage
    {
        /// <summary>Your locker: the story, the wrestler, health, numbers, contract, look.</summary>
        You,
        /// <summary>The coach's notebook: favored moves, fighting habits, what training buys.</summary>
        Moves,
        /// <summary>The news on TV: companies, champions, the rival, headlines.</summary>
        World,
        /// <summary>The trophy case: matches, timeline, record, rivalries, Hall of Fame.</summary>
        History,
    }

    /// <summary>What stands at a spot, and so what happens there.</summary>
    public enum WalkSpotKind { Door, Weights, Ropes, Sparring, Coach, Bench, Physio, Promoter, Person, Poster, Curtain, Locker, Tv, Calendar, Trophies }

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
        /// <summary>Stands to the left of their spot, not to the right of it: there is something to see on that side.</summary>
        public bool OnTheLeft;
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

        public static WalkRoom Get(WalkPlace place) => place == WalkPlace.Gym ? Gym : place == WalkPlace.LockerRoom ? LockerRoom : place == WalkPlace.Office ? Office : Corridor;

        // weights | sparring mat | ropes | coach's corner | door to the locker room
        public static readonly WalkRoom Gym = Make(WalkPlace.Gym, "Gym", 1040, 60, 990, 930,
            new[] { 760 },
            new WalkSpot { Kind = WalkSpotKind.Weights, X = 170, Label = "Lift weights" },
            new WalkSpot { Kind = WalkSpotKind.Sparring, X = 390, Label = "Spar" },
            new WalkSpot { Kind = WalkSpotKind.Ropes, X = 590, Label = "Run the ropes" },
            new WalkSpot { Kind = WalkSpotKind.Coach, X = 760, Label = "Talk to the coach" },
            new WalkSpot { Kind = WalkSpotKind.Door, X = 950, Label = "Locker room", To = WalkPlace.LockerRoom, ToX = 90 });

        // door to the gym | your own locker | bench | lockers with wrestlers in front | TV | physio table | calendar | office door | way out to the show (shut until show night)
        public static readonly WalkRoom LockerRoom = Make(WalkPlace.LockerRoom, "Locker room", 1560, 40, 1520, 90,
            new[] { 450, 620, 790 },
            new WalkSpot { Kind = WalkSpotKind.Door, X = 80, Label = "Gym", To = WalkPlace.Gym, ToX = 940 },
            new WalkSpot { Kind = WalkSpotKind.Locker, X = 210, Label = "Open your locker" },
            new WalkSpot { Kind = WalkSpotKind.Bench, X = 330, Label = "Sit down and rest" },
            new WalkSpot { Kind = WalkSpotKind.Tv, X = 1000, Label = "Watch TV" },
            new WalkSpot { Kind = WalkSpotKind.Physio, X = 1120, Label = "Talk to the physio" },
            new WalkSpot { Kind = WalkSpotKind.Calendar, X = 1290, Label = "Look at the calendar" },
            new WalkSpot { Kind = WalkSpotKind.Door, X = 1400, Label = "Promoter's office", To = WalkPlace.Office, ToX = 90 });

        // door to the locker room | trophy case | the promoter beside the desk
        public static readonly WalkRoom Office = Make(WalkPlace.Office, "Promoter's office", 712, 40, 672, 90,
            new int[0],
            new WalkSpot { Kind = WalkSpotKind.Door, X = 80, Label = "Locker room", To = WalkPlace.LockerRoom, ToX = 1390 },
            new WalkSpot { Kind = WalkSpotKind.Trophies, X = 302, Label = "Look at the trophy case" },
            new WalkSpot { Kind = WalkSpotKind.Promoter, X = 482, Label = "Talk to the promoter" });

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
        /// <summary>One of the big things money is for: <see cref="WalkChoice.Buys"/>. No week used.</summary>
        Buy,
        /// <summary>The next step of the wrestling school. No week used.</summary>
        BuySchool,
        /// <summary>Open <see cref="WalkChoice.Page"/> full screen; no week used.</summary>
        OpenPage,
        /// <summary>One week by itself, with a sensible move picked.</summary>
        QuickWeek,
        /// <summary>Time off: <see cref="WalkChoice.Weeks"/> weeks.</summary>
        SkipTime,
        /// <summary>The last match again, as highlights.</summary>
        WatchTape,
        /// <summary>Say <see cref="WalkChoice.Next"/>.</summary>
        More,
        /// <summary>Close the box and walk over to <see cref="WalkChoice.X"/> in this room.</summary>
        GoSee,
    }

    public sealed class WalkChoice
    {
        public string Label = "";
        /// <summary>What it costs or gives, in small print.</summary>
        public string Detail = "";
        public bool Enabled = true;
        public WalkDo Do;
        public CareerAction Action;
        public Purchase Buys;
        public WalkPage Page;
        public int Weeks, X;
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
