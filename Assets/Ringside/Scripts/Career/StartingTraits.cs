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

        public static Trait Default(Archetype a) => For(a)[0];

        public static bool Offers(Archetype a, Trait t) => Array.IndexOf(For(a), t) >= 0;

        /// <summary>The trait a rookie actually starts with: the pick if this archetype offers it, else the default.</summary>
        public static Trait Resolve(Archetype a, Trait picked) => picked != Trait.None && Offers(a, picked) ? picked : Default(a);
    }
}
