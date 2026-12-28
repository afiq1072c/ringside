using System;
using System.Collections.Generic;

namespace Ringside.Animation
{
    /// <summary>
    /// The short move-name caption shown over the action for each move ("SUPLEX", "LARIAT"), so a viewer always
    /// knows what he just saw. Pure C#: the presentation picks where and how long it shows. Works from the sequence
    /// name that plays on screen (variants, signature animations and new sequences included: an unknown name is
    /// simply shown in capitals), with a few renames for the generic sim ids and nothing for the non-moves
    /// (lock-ups, taunts, tags, covers) whose own animation already reads.
    /// </summary>
    public static class MoveCaptions
    {
        static readonly HashSet<string> Silent = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Grapple", "Lock-Up", "Clean Break", "Standoff", "Point", "Flex", "Crowd Taunt", "Taunt", "Tag", "Cover",
            "Celebrate", "Finisher",
        };

        static readonly Dictionary<string, string> Renames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "Slam", "BODY SLAM" },
            { "Floor Strike", "PUNCH" },
            { "Barricade Whip", "INTO THE BARRICADE" },
            { "Whip Clothesline", "CLOTHESLINE" },
            { "Whip Dropkick", "DROPKICK" },
            { "Whip Hip Toss", "HIP TOSS" },
            { "Whip Shoulder Block", "SHOULDER BLOCK" },
            { "Springboard", "SPRINGBOARD DROPKICK" },
            { "Submission Takedown", "CROSSFACE" },
        };

        /// <summary>
        /// Caption for <paramref name="sequence"/> (the animation that plays), or null when the move gets none.
        /// <paramref name="banner"/>: the name a HUD banner already shows for this move (finisher / signature), so the
        /// caption only adds the physical move when it says something the banner does not.
        /// </summary>
        public static string For(string sequence, string banner = null)
        {
            if (string.IsNullOrWhiteSpace(sequence)) return null;
            string s = sequence.Trim();
            int held = s.IndexOf(" (", StringComparison.Ordinal);
            if (held > 0) s = s.Substring(0, held);
            if (Silent.Contains(s)) return null;
            string text = Renames.TryGetValue(s, out var r) ? r : s.ToUpperInvariant();
            if (!string.IsNullOrWhiteSpace(banner))
            {
                string b = banner.Trim().TrimEnd('!').ToUpperInvariant();
                if (b == text || b.Contains(text) || text.Contains(b)) return null;
            }
            return text;
        }

        static readonly string[] Plural = { "CORNER CHOPS", "CORNER PUNCHES", "HEADSCISSORS" };

        /// <summary>The label as words for the booth: "a body slam", "an Irish whip", "a DDT", "corner chops"; null when it has no label.</summary>
        public static string Words(string sequence)
        {
            string label = For(sequence);
            if (label == null) return null;
            if (label == "INTO THE BARRICADE") return "a whip into the barricade";
            var words = label.ToLowerInvariant().Split(' ');
            for (int i = 0; i < words.Length; i++)
                switch (words[i])
                {
                    case "ddt": words[i] = "DDT"; break;
                    case "irish": words[i] = "Irish"; break;
                    case "german": words[i] = "German"; break;
                    case "boston": words[i] = "Boston"; break;
                }
            string text = string.Join(" ", words);
            if (Array.IndexOf(Plural, label) >= 0) return text;
            return ("aeiou".IndexOf(char.ToLowerInvariant(text[0])) >= 0 ? "an " : "a ") + text;
        }

        /// <summary>The small line under the caption: why it did not land, or how a counter came.</summary>
        public static string Sub(bool landed, bool reversal = false, bool counter = false, bool aerial = false)
        {
            if (reversal) return "REVERSAL";
            if (counter) return "COUNTER";
            return landed ? null : aerial ? "MISSED" : "BLOCKED";
        }
    }
}
