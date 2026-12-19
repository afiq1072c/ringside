using System;
using System.Collections.Generic;

namespace Ringside.Sim
{
    /// <summary>
    /// Per-wrestler NAMED signature moves. The sim still decides WHEN a signature happens from the archetype's
    /// signature move (<see cref="MoveCatalog.Signature"/>: same odds, same RNG stream); this class only names it
    /// and picks the animation sequence it plays with. Default names are derived from the wrestler's name with a
    /// stable hash (no RNG), so old saves without a signature get the same name every time they load.
    /// </summary>
    public static class SignatureMoves
    {
        // {L} = surname (last word of the name without the quoted nickname), {N} = nickname's last word (or {L}).
        static readonly string[] Powerhouse = { "{L}-Slam", "{L} Bomb", "{L} Spinebuster", "{N} Driver", "{L} Press Slam", "{N} Powerbomb" };
        static readonly string[] HighFlyer  = { "{L} Springboard", "{N} Moonsault", "{L} Missile Dropkick", "{N} Crossbody", "{L} Corkscrew", "{L} Springboard Dropkick" };
        static readonly string[] Technician = { "{L} Lock", "{N} Clutch", "{L} Crossface", "{L} Stretch", "{N} Crab", "{L} Suplex Lock" };
        static readonly string[] Showman    = { "{L} Lariat", "{N} Superkick", "{L} Elbow", "{L}-Line", "{N} Spotlight Lariat", "{L} Curtain Call" };

        /// <summary>Animation sequence ids a signature can play. Not every id is in moves.json yet: the move library falls
        /// back through <see cref="MoveCatalog.FallbackSequence"/> (Powerbomb to Slam, Springboard to Dropkick...).</summary>
        public const string AnimSlam = "Slam", AnimPowerbomb = "Powerbomb", AnimSpinebuster = "Spinebuster", AnimSuplex = "Suplex",
            AnimSubmission = "Submission Takedown", AnimSpringboard = "Springboard", AnimMoonsault = "Moonsault", AnimCrossbody = "Crossbody",
            AnimDropkick = "Dropkick", AnimLariat = "Lariat", AnimSuperkick = "Superkick", AnimElbow = "Elbow Drop";

        /// <summary>Keyword in the signature's name → the animation it plays (first match wins).</summary>
        static readonly (string key, string anim)[] Keywords =
        {
            ("springboard", AnimSpringboard), ("moonsault", AnimMoonsault), ("corkscrew", AnimMoonsault), ("shooting star", AnimMoonsault),
            ("crossbody", AnimCrossbody), ("cross body", AnimCrossbody), ("splash", AnimCrossbody), ("dropkick", AnimDropkick),
            ("superkick", AnimSuperkick), ("kick", AnimSuperkick), ("elbow", AnimElbow),
            ("lariat", AnimLariat), ("clothesline", AnimLariat), ("-line", AnimLariat), ("curtain call", AnimLariat),
            ("powerbomb", AnimPowerbomb), ("bomb", AnimPowerbomb), ("driver", AnimPowerbomb), ("spinebuster", AnimSpinebuster),
            ("suplex lock", AnimSubmission), ("suplex", AnimSuplex),
            ("lock", AnimSubmission), ("clutch", AnimSubmission), ("crossface", AnimSubmission), ("stretch", AnimSubmission),
            ("crab", AnimSubmission), ("hold", AnimSubmission), ("submission", AnimSubmission),
            ("slam", AnimSlam), ("press", AnimSlam),
        };

        /// <summary>The wrestler's signature name: their own if set, else the archetype default for their name.</summary>
        public static string NameFor(WrestlerSnapshot w)
        {
            if (w == null) return "signature";
            return !string.IsNullOrWhiteSpace(w.SignatureName) ? w.SignatureName.Trim() : DefaultName(w.Name, w.Archetype, w.FinisherName);
        }

        /// <summary>Animation sequence id for the wrestler's signature.</summary>
        public static string AnimFor(WrestlerSnapshot w) => w == null ? AnimSlam : AnimFor(NameFor(w), w.Archetype);

        public static string AnimFor(string signatureName, Archetype archetype)
        {
            string n = (signatureName ?? "").ToLowerInvariant();
            foreach (var (key, anim) in Keywords) if (n.Contains(key)) return anim;
            return DefaultAnim(archetype);
        }

        /// <summary>Animation when the name says nothing: the archetype's style (power slam, flying move, suplex, lariat).</summary>
        public static string DefaultAnim(Archetype a)
        {
            switch (a)
            {
                case Archetype.Powerhouse: return AnimSlam;
                case Archetype.HighFlyer: return AnimSpringboard;
                case Archetype.Technician: return AnimSuplex;
                default: return AnimLariat;
            }
        }

        /// <summary>Archetype-flavoured default ("Sal-Slam", "Reyes Springboard", "Arata Lock"), stable for a name. Never equal to the finisher.</summary>
        public static string DefaultName(string wrestlerName, Archetype a, string finisherName = null)
        {
            var pool = Pool(a);
            SplitName(wrestlerName, out string surname, out string nick);
            int start = (int)(StableHash(wrestlerName ?? "") % (uint)pool.Length);
            for (int k = 0; k < pool.Length; k++)
            {
                string name = pool[(start + k) % pool.Length].Replace("{L}", surname).Replace("{N}", nick);
                if (string.IsNullOrEmpty(finisherName) || !string.Equals(name, finisherName.Trim(), StringComparison.OrdinalIgnoreCase)) return name;
            }
            return pool[start].Replace("{L}", surname).Replace("{N}", nick) + " Special";
        }

        /// <summary>Example names for a wrestler, for the create-wrestler screen.</summary>
        public static List<string> Suggestions(string wrestlerName, Archetype a)
        {
            SplitName(wrestlerName, out string surname, out string nick);
            var list = new List<string>();
            foreach (var p in Pool(a))
            {
                string s = p.Replace("{L}", surname).Replace("{N}", nick);
                if (!list.Contains(s)) list.Add(s);
            }
            return list;
        }

        static string[] Pool(Archetype a)
        {
            switch (a)
            {
                case Archetype.Powerhouse: return Powerhouse;
                case Archetype.HighFlyer: return HighFlyer;
                case Archetype.Technician: return Technician;
                default: return Showman;
            }
        }

        /// <summary>"Kenji \"The Blade\" Arata" → surname "Arata", nickname "Blade". No nickname → both the surname.</summary>
        public static void SplitName(string full, out string surname, out string nick)
        {
            full = (full ?? "").Trim();
            string plain = full, nickPart = "";
            int q1 = full.IndexOf('"');
            int q2 = q1 >= 0 ? full.IndexOf('"', q1 + 1) : -1;
            if (q1 >= 0 && q2 > q1)
            {
                nickPart = full.Substring(q1 + 1, q2 - q1 - 1).Trim();
                plain = (full.Substring(0, q1) + " " + full.Substring(q2 + 1)).Trim();
            }
            surname = LastWord(plain);
            if (surname.Length == 0) surname = LastWord(nickPart);
            if (surname.Length == 0) surname = "Rookie";
            nick = LastWord(nickPart);
            if (nick.Length == 0) nick = surname;
        }

        static string LastWord(string s)
        {
            var parts = (s ?? "").Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            return parts.Length == 0 ? "" : parts[parts.Length - 1].Trim('"', '\'', ',', '.');
        }

        /// <summary>FNV-1a over the characters (string.GetHashCode is randomized per process on .NET Core).</summary>
        static uint StableHash(string s)
        {
            uint h = 2166136261;
            foreach (char c in s) { h ^= c; h *= 16777619; }
            return h;
        }
    }
}
