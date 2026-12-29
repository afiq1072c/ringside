using System;
using System.Collections.Generic;
using Ringside.Sim;

// Static definitions as pure C# data. A Unity ScriptableObject layer mirrors these
// (WrestlerData / PromotionData / TierIntro assets); career logic only reads these defs.

namespace Ringside.Career
{
    public sealed class WrestlerTemplate
    {
        public string Id;
        public string Name;
        public Archetype Archetype;
        public int Power, Speed, Toughness, Charisma, Stamina;
        public int Age;
        public Trait[] Traits;
        public string Finisher;
        public FinishType FinisherType;
        /// <summary>Named signature move (null/"" = SignatureMoves default for the name and archetype).</summary>
        public string Signature;
        public string Hometown, Dream, Fear, Taunt;
        public int Chemistry;
    }

    public enum CalendarKind { Tournament, RoundRobinTournament, RoadToTitle, BigShow }

    public sealed class CalendarEventDef
    {
        public string Name;
        public CalendarKind Kind;
        public int Period;
        public int Offset;
    }

    public sealed class TitleDef
    {
        public string Id;
        public string Name;
        public bool IsTag;
        /// <summary>The promotion's top title (a tier-2 win of it qualifies for tier 3).</summary>
        public bool IsTop;
    }

    public sealed class PromotionDef
    {
        public string Id;
        public string Name;
        public int Tier;
        public string Vibe;
        public string WhyItMatters;
        public string Promoter;
        public string Arena;
        public bool IsAntagonist;
        public bool OffersContracts;
        public TitleDef[] Titles;
        public CalendarEventDef[] Calendar;
    }

    /// <summary>Tier intro card (shown once on debut at a new tier).</summary>
    public sealed class TierIntroCard
    {
        public int Tier;
        public string PromotionName;
        public string Vibe;
        public string Champion;
        public string WhyItMatters;
    }

    public static class PresetWrestlers
    {
        public static readonly WrestlerTemplate[] Opponents =
        {
            new WrestlerTemplate { Id = "mulligan", Name = "\"Mad Dog\" Mulligan", Archetype = Archetype.Powerhouse,
                Power = 62, Speed = 38, Toughness = 58, Charisma = 45, Stamina = 50, Age = 33,
                Traits = new[] { Trait.IronWill, Trait.GlassCannon }, Finisher = "Junkyard Driver", Signature = "Mulli-Slam", FinisherType = FinishType.Pinfall,
                Hometown = "Pittsburgh", Dream = "headline a stadium before his knees give out", Fear = "being forgotten", Taunt = "howls at the lights", Chemistry = 40 },
            new WrestlerTemplate { Id = "arata", Name = "Kenji \"The Blade\" Arata", Archetype = Archetype.Technician,
                Power = 50, Speed = 58, Toughness = 52, Charisma = 44, Stamina = 62, Age = 29,
                Traits = new[] { Trait.Veteran, Trait.IronWill }, Finisher = "Katana Lock", Signature = "Blade Crossface", FinisherType = FinishType.Submission,
                Hometown = "Osaka", Dream = "win the Climax League", Fear = "a sloppy match", Taunt = "bows, then smirks", Chemistry = 60 },
            new WrestlerTemplate { Id = "reyes", Name = "\"Skyline\" Sammy Reyes", Archetype = Archetype.HighFlyer,
                Power = 40, Speed = 68, Toughness = 42, Charisma = 58, Stamina = 55, Age = 24,
                Traits = new[] { Trait.ComebackKid, Trait.CrowdFavorite }, Finisher = "Skyline Splash", Signature = "Skyline Springboard", FinisherType = FinishType.Pinfall,
                Hometown = "San Antonio", Dream = "buy his mother a house", Fear = "heights, secretly", Taunt = "points to the rafters", Chemistry = 70 },
            new WrestlerTemplate { Id = "vance", Name = "Dolores \"Diva\" Vance", Archetype = Archetype.Showman,
                Power = 45, Speed = 52, Toughness = 46, Charisma = 70, Stamina = 50, Age = 31,
                Traits = new[] { Trait.Showman, Trait.CrowdFavorite }, Finisher = "Curtain Call", Signature = "Diva Superkick", FinisherType = FinishType.Pinfall,
                Hometown = "Las Vegas", Dream = "her name in lights on the Strip", Fear = "an empty building", Taunt = "blows a kiss to the hard cam", Chemistry = 55 },
            new WrestlerTemplate { Id = "kowalski", Name = "\"Big Iron\" Bruno Kowalski", Archetype = Archetype.Powerhouse,
                Power = 70, Speed = 32, Toughness = 66, Charisma = 40, Stamina = 48, Age = 38,
                Traits = new[] { Trait.IronWill, Trait.Veteran }, Finisher = "Iron Curtain", Signature = "Big Iron Powerbomb", FinisherType = FinishType.Pinfall,
                Hometown = "Gdansk by way of Chicago", Dream = "one more title before retirement", Fear = "the young guys passing him by", Taunt = "flexes and stares", Chemistry = 45 },
            new WrestlerTemplate { Id = "lindqvist", Name = "Theo \"The Professor\" Lindqvist", Archetype = Archetype.Technician,
                Power = 48, Speed = 50, Toughness = 55, Charisma = 52, Stamina = 64, Age = 41,
                Traits = new[] { Trait.Veteran, Trait.Mentor }, Finisher = "Thesis Stretch", Signature = "Lecture Hall Suplex", FinisherType = FinishType.Submission,
                Hometown = "Gothenburg", Dream = "train the next world champion", Fear = "his students forgetting the basics", Taunt = "adjusts imaginary glasses", Chemistry = 65 },
            new WrestlerTemplate { Id = "valentine", Name = "\"Neon\" Nico Valentine", Archetype = Archetype.Showman,
                Power = 46, Speed = 62, Toughness = 38, Charisma = 66, Stamina = 46, Age = 26,
                Traits = new[] { Trait.GlassCannon, Trait.Showman }, Finisher = "Neon Lights", Signature = "Neon-Line Lariat", FinisherType = FinishType.Pinfall,
                Hometown = "Miami", Dream = "go viral every single week", Fear = "the lights going out", Taunt = "poses like a nightclub sign", Chemistry = 50 },
            new WrestlerTemplate { Id = "harlan", Name = "\"Grizzly\" Gus Harlan", Archetype = Archetype.Powerhouse,
                Power = 64, Speed = 40, Toughness = 62, Charisma = 42, Stamina = 56, Age = 30,
                Traits = new[] { Trait.ComebackKid, Trait.IronWill }, Finisher = "Bear Trap", Signature = "Grizzly Spinebuster", FinisherType = FinishType.Submission,
                Hometown = "Anchorage", Dream = "put his hometown on the map", Fear = "losing in front of his family", Taunt = "roars at the front row", Chemistry = 48 },
        };

        /// <summary>The parallel-arc Rival and their antagonist manager.</summary>
        public static readonly WrestlerTemplate Rival = new WrestlerTemplate
        {
            Id = "rival", Name = "\"Golden Boy\" Grant Sterling", Archetype = Archetype.Technician,
            Power = 44, Speed = 46, Toughness = 44, Charisma = 52, Stamina = 46, Age = 21,
            Traits = new[] { Trait.Showman, Trait.ComebackKid }, Finisher = "Gold Standard", Signature = "Golden Clutch", FinisherType = FinishType.Pinfall,
            Hometown = "Greenwich", Dream = "be the youngest world champion ever", Fear = "being second to you", Taunt = "polishes an imaginary belt", Chemistry = 40,
        };
        public const string RivalManagerName = "Silas Crane";
        /// <summary>Who takes the wrestlers of Apex to dinner and asks about their dreams: never Crane, who is nobody's friend.</summary>
        public const string ApexBookerName = "Apex booker Lorraine Tully";
        /// <summary>Who has Apex, and the next rivals, once the story is over and Crane is gone from ringside for good.</summary>
        public const string LaterManagerName = "Desmond Pike";
        public const string LaterApexVibe = "Slick, cold and under new management. " + LaterManagerName + " kept the contracts and changed the name on them.";

        public static readonly PromotionDef[] Promotions =
        {
            new PromotionDef { Id = "backyard", Name = "The Backyard Circuit", Tier = 0, OffersContracts = false,
                Vibe = "Trampolines, lawn chairs and one borrowed camcorder.",
                WhyItMatters = "Nobody's watching. That's the point: this is where you learn to fall.",
                Promoter = "Whoever owns the trampoline", Arena = "Dale's Backyard",
                Titles = new[] { new TitleDef { Id = "backyard_belt", Name = "Backyard Hardcore Belt", IsTop = true } },
                Calendar = new[]
                {
                    new CalendarEventDef { Name = "Belt in the Shed", Kind = CalendarKind.RoadToTitle, Period = 20, Offset = 12 },
                    new CalendarEventDef { Name = "Block Party Brawl", Kind = CalendarKind.BigShow, Period = Balance.CalendarBigShowPeriod, Offset = 18 },
                } },
            new PromotionDef { Id = "rbw", Name = "Rust Belt Wrestling", Tier = 1, OffersContracts = true,
                Vibe = "A VFW hall, two hundred loud regulars and a promoter who knows your name.",
                WhyItMatters = "Big Earl books on gut feeling. Impress him and the whole region hears about it.",
                Promoter = "Big Earl Dawson", Arena = "VFW Post 117",
                Titles = new[] { new TitleDef { Id = "rbw_regional", Name = "RBW Regional Championship", IsTop = true } },
                Calendar = new[]
                {
                    new CalendarEventDef { Name = "Rust Belt Rumble Cup", Kind = CalendarKind.Tournament, Period = Balance.CalendarTournamentPeriod, Offset = 20 },
                    new CalendarEventDef { Name = "Road to the Regional Title", Kind = CalendarKind.RoadToTitle, Period = Balance.CalendarRoadToTitlePeriod, Offset = 8 },
                    new CalendarEventDef { Name = "Homecoming Night", Kind = CalendarKind.BigShow, Period = Balance.CalendarBigShowPeriod, Offset = 13 },
                } },
            new PromotionDef { Id = "ccw", Name = "Coastal Championship Wrestling", Tier = 1, OffersContracts = true,
                Vibe = "Boardwalk shows under string lights; the tourists cheer for anyone who bleeds.",
                WhyItMatters = "Momma Reyes has sent three wrestlers to TV. She's always watching.",
                Promoter = "Momma Reyes", Arena = "Seaside Pavilion",
                Titles = new[] { new TitleDef { Id = "ccw_heritage", Name = "CCW Heritage Title", IsTop = true } },
                Calendar = new[]
                {
                    new CalendarEventDef { Name = "Boardwalk Bracket", Kind = CalendarKind.Tournament, Period = Balance.CalendarTournamentPeriod, Offset = 0 },
                    new CalendarEventDef { Name = "Road to the Heritage Title", Kind = CalendarKind.RoadToTitle, Period = Balance.CalendarRoadToTitlePeriod, Offset = 16 },
                    new CalendarEventDef { Name = "Summer Splash", Kind = CalendarKind.BigShow, Period = Balance.CalendarBigShowPeriod, Offset = 4 },
                } },
            new PromotionDef { Id = "ptwa", Name = "Prime Time Wrestling Alliance", Tier = 2, OffersContracts = true,
                Vibe = "Cable TV, sponsors' logos on the apron and a ratings chart on the office wall.",
                WhyItMatters = "Ratings matter here. Deliver on TV and the big leagues take your call.",
                Promoter = "Network exec Dana Pruitt", Arena = "Civic Center",
                Titles = new[]
                {
                    new TitleDef { Id = "ptwa_midcard", Name = "PTWA Mid-Card Title", IsTop = true },
                    new TitleDef { Id = "ptwa_tag", Name = "PTWA Tag Team Titles", IsTag = true },
                },
                Calendar = new[]
                {
                    new CalendarEventDef { Name = "Prime Time Crown Cup", Kind = CalendarKind.Tournament, Period = Balance.CalendarTournamentPeriod, Offset = 30 },
                    new CalendarEventDef { Name = "Road to the Mid-Card Title", Kind = CalendarKind.RoadToTitle, Period = Balance.CalendarRoadToTitlePeriod, Offset = 4 },
                    new CalendarEventDef { Name = "TV Spectacular", Kind = CalendarKind.BigShow, Period = Balance.CalendarBigShowPeriod, Offset = 10 },
                } },
            new PromotionDef { Id = "apex", Name = "Apex Pro Wrestling", Tier = 2, OffersContracts = true, IsAntagonist = true,
                Vibe = "Slick, cold and run by " + RivalManagerName + ". Everyone here works for the Golden Boy.",
                WhyItMatters = "The rival promotion. Beat them on their own show and the whole business notices.",
                Promoter = RivalManagerName, Arena = "Apex Arena",
                Titles = new[]
                {
                    new TitleDef { Id = "apex_tv", Name = "Apex Television Title", IsTop = true },
                    new TitleDef { Id = "apex_tag", Name = "Apex Tag Titles", IsTag = true },
                },
                Calendar = new[]
                {
                    new CalendarEventDef { Name = "Apex Gauntlet", Kind = CalendarKind.Tournament, Period = Balance.CalendarTournamentPeriod, Offset = 10 },
                    new CalendarEventDef { Name = "Road to the TV Title", Kind = CalendarKind.RoadToTitle, Period = Balance.CalendarRoadToTitlePeriod, Offset = 14 },
                    new CalendarEventDef { Name = "Apex Overdrive", Kind = CalendarKind.BigShow, Period = Balance.CalendarBigShowPeriod, Offset = 22 },
                } },
            new PromotionDef { Id = "gppw", Name = "Grand Pacific Pro Wrestling", Tier = 3, OffersContracts = true,
                Vibe = "Sold-out domes, press conferences, politics in every hallway.",
                WhyItMatters = "The top of the mountain. Everyone expects greatness; the media will tell you when you aren't.",
                Promoter = "Chairman Ishida", Arena = "Grand Dome",
                Titles = new[]
                {
                    new TitleDef { Id = "gppw_world", Name = "GPPW World Heavyweight Championship", IsTop = true },
                    new TitleDef { Id = "gppw_tag", Name = "GPPW Tag Team Championship", IsTag = true },
                },
                Calendar = new[]
                {
                    new CalendarEventDef { Name = "Climax League", Kind = CalendarKind.RoundRobinTournament, Period = Balance.CalendarTournamentPeriod, Offset = 25 },
                    new CalendarEventDef { Name = "Junior Clash", Kind = CalendarKind.Tournament, Period = Balance.CalendarTournamentPeriod, Offset = 5 },
                    new CalendarEventDef { Name = "Road to the World Title", Kind = CalendarKind.RoadToTitle, Period = 30, Offset = 15 },
                    new CalendarEventDef { Name = "Dome Spectacular", Kind = CalendarKind.BigShow, Period = 52, Offset = 0 },
                } },
        };

        public static PromotionDef Promotion(string id)
        {
            foreach (var p in Promotions) if (p.Id == id) return p;
            return null;
        }

        public static List<PromotionDef> PromotionsAt(int tier)
        {
            var l = new List<PromotionDef>();
            foreach (var p in Promotions) if (p.Tier == tier) l.Add(p);
            return l;
        }

        public static TitleDef Title(string titleId, out PromotionDef owner)
        {
            foreach (var p in Promotions)
                foreach (var t in p.Titles)
                    if (t.Id == titleId) { owner = p; return t; }
            owner = null;
            return null;
        }

        // Generated roster names (implied rosters)
        public static readonly string[] FirstNames =
        {
            "Rocco", "Dusty", "Marcus", "Tomas", "Jax", "Eli", "Brock", "Silvio", "Dante", "Hector", "Ivan", "Cal", "Rex", "Milo", "Otis",
            "Vera", "Nadia", "Roxy", "Kai", "Luther", "Duke", "Ozzie", "Benny", "Quinn", "Zeke", "Ricky", "Tank", "Hank", "Cole", "Ash",
            "Abel", "Ansel", "Archie", "Axel", "Bea", "Boone", "Bram", "Bruno", "Carmen", "Cass", "Cyrus", "Dario",
            "Dee", "Dex", "Dominic", "Edda", "Emil", "Enzo", "Ezra", "Felix", "Finn", "Flora", "Gage", "Gino",
            "Greta", "Gus", "Harlan", "Hugo", "Ida", "Ines", "Isaac", "Jett", "Joss", "Juno", "Kel", "Knox",
            "Lana", "Leif", "Lew", "Lio", "Lola", "Lorne", "Mack", "Mags", "Mateo", "Mavis", "Moe", "Nash",
            "Nico", "Nils", "Orla", "Oskar", "Pax", "Pearl", "Perry", "Rafe", "Ramona", "Remy", "Rhys", "Rollo",
            "Rosa", "Rufus", "Sal", "Saul", "Sid", "Sonny", "Stellan", "Tad", "Teddy", "Thea", "Toby", "Trent",
            "Vaughn", "Vic", "Vince", "Wade", "Walt", "Wes", "Wren", "Xavi", "Yara", "Yusuf", "Zane", "Zora",
            "Augie", "Basil", "Clem", "Della", "Ebba", "Fritz", "Gil", "Hattie", "Iggy", "Jonah", "Kasper", "Lars",
            "Mina", "Ned", "Opal", "Pim", "Ruben", "Sven", "Tova", "Uri", "Viggo", "Willa",
        };
        public static readonly string[] LastNames =
        {
            "Steele", "Cruz", "Malone", "Novak", "Briggs", "Kane", "Ortega", "Fontaine", "Brennan", "Okafor", "Petrov", "Hayes", "Vargas",
            "Sullivan", "Moreau", "Tanaka", "Kowal", "Rivers", "Blackwood", "Castillo", "Duggan", "Frost", "Holloway", "Lynch", "Marsh",
            "Abbott", "Ashby", "Bale", "Barros", "Becker", "Bello", "Boyle", "Cardell", "Carver", "Cato", "Chase", "Colby",
            "Corrigan", "Dacosta", "Dalton", "Daley", "Denholm", "Dorsey", "Drummond", "Eastman", "Ellery", "Esparza", "Falk", "Farrow",
            "Finch", "Flint", "Gallo", "Garrity", "Granger", "Greer", "Haddad", "Hale", "Harker", "Haugen", "Ibarra", "Ives",
            "Jansen", "Jarrett", "Keane", "Kessler", "Kirby", "Kuroda", "Lacey", "Larkin", "Ledger", "Lindqvist", "Lomax", "Macrae",
            "Madsen", "Mercer", "Monroe", "Navarro", "Nakamura", "Oduya", "Orsini", "Paxton", "Pemberton", "Quill", "Quintero", "Radley",
            "Ramsey", "Renard", "Rhodes", "Roake", "Rooke", "Sandoval", "Sato", "Sawyer", "Sefton", "Sharpe", "Slade", "Sorensen",
            "Stroud", "Tamura", "Thorne", "Tillman", "Truelove", "Upton", "Valente", "Vickery", "Verity", "Voss", "Wakefield", "Walsh",
            "Ward", "Whitlock", "Winslow", "Yates", "Zamora", "Zielinski", "Ambrose", "Birch", "Cullen", "Dunmore", "Ekberg", "Fairbanks",
            "Gorski", "Hollis", "Iverson", "Kettering", "Lowry", "Marlow", "Nygaard", "Pryce", "Reyes",
        };
        public static readonly string[] Nicknames =
        {
            "The Hammer", "Wildcard", "Bulldozer", "Silk", "The Viper", "Lights Out", "Hurricane", "The Tank", "Chainsaw", "Showtime",
            "The Machine", "Iceman", "Firecracker", "Highlight", "The Wall", "Mayhem", "Gentleman", "Rattlesnake", "Thunder", "Scrapper",
            "Anvil", "Avalanche", "Backdraft", "Bear Trap", "Big Easy", "Blackout", "Bluebird", "Bonesaw", "Boxcar", "Brickyard", "Buzzsaw", "Cannonball",
            "Cobra", "Comet", "Crowbar", "Cyclone", "Dynamo", "Earthquake", "Fuse", "Gale Force", "Gold Tooth", "Grizzly", "Gunpowder", "Hacksaw",
            "Halfpipe", "High Tide", "Ironside", "Jackknife", "Jukebox", "Kingpin", "Landslide", "Lumberjack", "Mad Dog", "Magpie", "Midnight", "Moose",
            "Night Shift", "Nitro", "Outlaw", "Pile Driver", "Pistol", "Quicksand", "Ransom", "Razor", "Red Light", "Riptide", "Roadblock", "Rocket",
            "Sandman", "Sawmill", "Scorpion", "Sidewinder", "Sledge", "Smokestack", "Snake Eyes", "Southpaw", "Spitfire", "Steamroller", "Stonewall", "Switchblade",
            "Tidal Wave", "Torpedo", "Tombstone", "Turbo", "Undertow", "Voltage", "Warhorse", "Whiplash", "Wolverine", "Wrecking Ball", "Zigzag", "Blizzard",
            "Bandit", "Coyote", "Diesel", "Falcon", "Howitzer", "Jackpot", "Locomotive", "Mudslide",
        };
        public static readonly string[] Hometowns =
        {
            "Detroit", "Tulsa", "Cork", "Monterrey", "Winnipeg", "Baton Rouge", "Liverpool", "Fresno", "Halifax", "Boise", "Nagoya",
            "Glasgow", "El Paso", "Duluth", "Brisbane", "Memphis",
        };
        public static readonly string[] Dreams =
        {
            "main-event a big show", "hold any title, just once", "make his dad proud", "pay off the van", "wrestle in Japan",
            "prove the doubters wrong", "get on TV", "retire on his own terms",
        };
        public static readonly string[] Fears =
        {
            "getting hurt again", "being a nobody", "letting the town down", "the office", "growing old in the business",
            "a quiet crowd", "being exposed as a fraud",
        };
        public static readonly string[] Taunts =
        {
            "slaps the mat three times", "cups an ear to the crowd", "tears at his shirt", "mimes a phone call", "points to his wrist",
            "throws up the horns", "salutes the hard camera",
        };
        // A random finisher must end the way its name says: holds win by submission, everything else by three count.
        public static readonly string[] PinFinishers =
        {
            "Lights Out Lariat", "Final Word", "Sunset Flip Bomb", "Brainbuster", "Spinebuster", "Shooting Star",
            "Last Call", "Powerbomb", "Diving Elbow", "Rolling Cutter", "Night Shift Driver", "Midnight Moonsault", "Curfew Superkick",
        };
        public static readonly string[] HoldFinishers = { "Ankle Lock", "Crossface", "Boston Crab", "Sharpshooter", "Cross Armbreaker",
            "Sleeper Hold", "Figure Four", "Juji Armbar", "Scorpion Deathlock", "Rear Naked Choke",
        };
        public static string[] FinishersFor(FinishType type) => type == FinishType.Submission ? HoldFinishers : PinFinishers;

        /// <summary>Another listed finisher of the same kind than <paramref name="taken"/>, the same one every time for <paramref name="key"/>.</summary>
        public static string OtherFinisher(string taken, FinishType type, string key)
        {
            var list = FinishersFor(type);
            int h = 0;
            foreach (char c in key ?? "") h = (h * 31 + c) & 0x7fffffff;
            int i = h % list.Length;
            return list[i] == taken ? list[(i + 1) % list.Length] : list[i];
        }

        /// <summary>The finish a listed name needs; any other name keeps what it had.</summary>
        public static FinishType TypeFor(string name, FinishType had) =>
            Array.IndexOf(HoldFinishers, name) >= 0 ? FinishType.Submission : Array.IndexOf(PinFinishers, name) >= 0 ? FinishType.Pinfall : had;

        /// <summary>Generated opponent for an implied roster. Same stat philosophy: tier base ± spread.</summary>
        public static WrestlerTemplate Generate(Random rng, int tier, double varianceMultiplier = 1.0)
        {
            string first = FirstNames[rng.Next(FirstNames.Length)];
            string last = LastNames[rng.Next(LastNames.Length)];
            string nick = Nicknames[rng.Next(Nicknames.Length)];
            int spread = (int)Math.Round(Balance.OpponentStatSpread[tier] * varianceMultiplier);
            int b = Balance.OpponentStatBase[tier];
            int S() => Math.Max(Balance.StatMin, Math.Min(Balance.StatMax, b + rng.Next(-spread, spread + 1)));
            var arch = (Archetype)rng.Next(4);
            var pool = new[] { Trait.ComebackKid, Trait.GlassCannon, Trait.CrowdFavorite, Trait.IronWill, Trait.Showman, Trait.Veteran };
            var t1 = pool[rng.Next(pool.Length)];
            var t2 = pool[rng.Next(pool.Length)];
            int power = S(), speed = S(), toughness = S(), charisma = S(), stamina = S();
            int age = 21 + rng.Next(18);
            int finisherRoll = rng.Next(1 << 30);
            var finishType = rng.Next(4) == 0 ? FinishType.Submission : FinishType.Pinfall;
            var finishers = FinishersFor(finishType);
            string finisher = finishers[finisherRoll % finishers.Length];
            return new WrestlerTemplate
            {
                Id = "", Name = first + " \"" + nick + "\" " + last, Archetype = arch,
                Power = power, Speed = speed, Toughness = toughness, Charisma = charisma, Stamina = stamina,
                Age = age,
                Traits = t1 == t2 ? new[] { t1 } : new[] { t1, t2 },
                Finisher = finisher, FinisherType = finishType,
                Hometown = Hometowns[rng.Next(Hometowns.Length)], Dream = Dreams[rng.Next(Dreams.Length)],
                Fear = Fears[rng.Next(Fears.Length)], Taunt = Taunts[rng.Next(Taunts.Length)], Chemistry = 30 + rng.Next(50),
            };
        }

        public static string RookieName(Random rng) =>
            FirstNames[rng.Next(FirstNames.Length)] + " " + LastNames[rng.Next(LastNames.Length)];
    }
}
