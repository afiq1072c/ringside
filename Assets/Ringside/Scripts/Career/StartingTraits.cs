using System;
using Ringside.Sim;

namespace Ringside.Career
{
    /// <summary>
    /// The starting-trait picks on the new career screen: three per archetype, the first is the default
    /// (the trait every rookie of that archetype had before the pick existed). Effects live in the match
    /// sim; tuning numbers in Balance.Traits.cs.
    /// </summary>
    public static class StartingTraits
    {
        static readonly Trait[] Powerhouse = { Trait.IronWill, Trait.BruteForce, Trait.Juggernaut };
        static readonly Trait[] Technician = { Trait.Veteran, Trait.SubmissionSpecialist, Trait.CounterWrestler };
        static readonly Trait[] HighFlyer = { Trait.ComebackKid, Trait.Daredevil, Trait.SpringboardArtist };
        static readonly Trait[] Showman = { Trait.Showman, Trait.CrowdFavorite, Trait.MicWorker };

        /// <summary>The archetype's options, default first. Returns a copy.</summary>
        public static Trait[] For(Archetype a)
        {
            switch (a)
            {
                case Archetype.Powerhouse: return (Trait[])Powerhouse.Clone();
                case Archetype.Technician: return (Trait[])Technician.Clone();
                case Archetype.HighFlyer: return (Trait[])HighFlyer.Clone();
                default: return (Trait[])Showman.Clone();
            }
        }

        public static string Name(Trait t)
        {
            switch (t)
            {
                case Trait.ComebackKid: return "Comeback Kid";
                case Trait.GlassCannon: return "Glass Cannon";
                case Trait.CrowdFavorite: return "Crowd Favorite";
                case Trait.IronWill: return "Iron Will";
                case Trait.OldLion: return "Old Lion";
                case Trait.RingGeneral: return "Ring General";
                case Trait.BruteForce: return "Brute Force";
                case Trait.Juggernaut: return "Juggernaut";
                case Trait.SubmissionSpecialist: return "Submission Specialist";
                case Trait.CounterWrestler: return "Counter Wrestler";
                case Trait.Daredevil: return "Daredevil";
                case Trait.SpringboardArtist: return "Springboard Artist";
                case Trait.MicWorker: return "Mic Worker";
                default: return t.ToString();
            }
        }
        public static string Blurb(Trait t)
        {
            switch (t)
            {
                case Trait.ComebackKid: return "Rallies hardest when behind.";
                case Trait.GlassCannon: return "Hits harder, breaks easier.";
                case Trait.CrowdFavorite: return "The crowd carries them.";
                case Trait.IronWill: return "Kicks out when others stay down.";
                case Trait.Showman: return "Big moments get bigger.";
                case Trait.Veteran: return "Ring smarts: wastes nothing.";
                case Trait.Mentor: return "Makes partners and students better.";
                case Trait.OldLion: return "Veteran trait: +momentum when nearly beaten.";
                case Trait.RingGeneral: return "Veteran trait: opponents struggle to land finishers.";
                case Trait.BruteForce: return "Power moves knock the fight out of people.";
                case Trait.Juggernaut: return "Shrugs off hits while in control.";
                case Trait.SubmissionSpecialist: return "Once the hold is locked in, the ropes are a long way off.";
                case Trait.CounterWrestler: return "Makes you pay for every miss.";
                case Trait.Daredevil: return "Big risks, big rewards. Big misses hurt.";
                case Trait.SpringboardArtist: return "Speed moves land more often.";
                case Trait.MicWorker: return "Taunts get under the opponent's skin.";
                default: return "";
            }
        }

        public static Trait Default(Archetype a) => For(a)[0];

        public static bool Offers(Archetype a, Trait t) => Array.IndexOf(For(a), t) >= 0;

        /// <summary>The trait a rookie actually starts with: the pick if this archetype offers it, else the default.</summary>
        public static Trait Resolve(Archetype a, Trait picked) => picked != Trait.None && Offers(a, picked) ? picked : Default(a);
    }
}
