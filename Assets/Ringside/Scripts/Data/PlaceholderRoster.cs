using System.Collections.Generic;
using Ringside.Sim;

namespace Ringside.Data
{
    /// <summary>Placeholder wrestlers for the Match Sandbox and tests of the presentation (not the career's 8 preset templates).</summary>
    public static class PlaceholderRoster
    {
        public static List<WrestlerSnapshot> All() => new List<WrestlerSnapshot>
        {
            W("Brick Mulligan", Archetype.Powerhouse, 78, 42, 70, 48, 60, "Brickhouse Bomb", FinishType.Pinfall, "Dockside", Trait.IronWill),
            W("Kid Comet", Archetype.HighFlyer, 45, 82, 48, 62, 58, "Comet Crash", FinishType.Pinfall, "Sunnyvale", Trait.ComebackKid, Trait.CrowdFavorite),
            W("Professor Hold", Archetype.Technician, 58, 55, 64, 40, 74, "Final Exam", FinishType.Submission, "Old Mill", Trait.Veteran),
            W("Velvet Vance", Archetype.Showman, 55, 58, 50, 84, 52, "Velvet Rope", FinishType.Pinfall, "Las Palmas", Trait.Showman),
            W("Mad Dog Rourke", Archetype.Powerhouse, 82, 38, 58, 45, 55, "Dog Pound", FinishType.Pinfall, "Southside", Trait.GlassCannon),
            W("Lulu Lightning", Archetype.HighFlyer, 40, 88, 42, 70, 60, "Thunderclap", FinishType.Pinfall, "Rivertown", Trait.CrowdFavorite),
        };

        static WrestlerSnapshot W(string name, Archetype a, int pow, int spd, int tough, int cha, int sta, string finisher, FinishType ft, string town, params Trait[] traits) =>
            new WrestlerSnapshot
            {
                Name = name, Archetype = a, Power = pow, Speed = spd, Toughness = tough, Charisma = cha, Stamina = sta,
                FinisherName = finisher, FinisherType = ft, SignatureName = SignatureMoves.DefaultName(name, a, finisher), Hometown = town, Traits = new List<Trait>(traits), Popularity = 50, Chemistry = 60,
            };
    }
}
