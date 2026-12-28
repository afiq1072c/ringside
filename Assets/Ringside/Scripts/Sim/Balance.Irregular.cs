// Balance.Irregular.cs: tuning for the rare count-out and disqualification finishes (MatchSimulator.Irregular.cs).
//
// Part of Ringside.Core (noEngineReferences = true): never reference UnityEngine.

namespace Ringside
{
    public static partial class Balance
    {
        /// <summary>THE SWITCH. False = every match ends by pinfall or submission (or on the iron man clock), as before.</summary>
        public static readonly bool IrregularFinishes = true;
        /// <summary>Chance that a match which may end this way does (see MatchSimulator.MayEndIrregularly). Tag, title, story and
        /// late tournament matches never do, so this is higher than the 1 match in 25 it comes to over a career.</summary>
        public const double IrregularFinishChance = 0.13;
        /// <summary>In a career, at most one in this many weeks, and never twice against the same opponent.</summary>
        public const int IrregularGapWeeks = 15;
        /// <summary>Of those, how many are disqualifications. The rest are count-outs.</summary>
        public const double DisqualificationShare = 0.4;
        /// <summary>How long before the match would have ended the scripted finish may begin (ticks).</summary>
        public const int CountOutLeadTicks = 14;
        public const int DisqualificationLeadTicks = 8;
        /// <summary>The count at which the winner rolls back in alone. The other man lies there for the rest of it.</summary>
        public const int CountOutReturnAt = 5;

        // ---- on screen (director seconds)
        /// <summary>How long each count hangs while one man lies outside.</summary>
        public const float CountOutBeatSeconds = 1.1f;
        /// <summary>The ten itself: the bell comes at once.</summary>
        public const float CountOutTenSeconds = 0.45f;
        /// <summary>How far the referee sends a disqualified man from the one he hit (screen px).</summary>
        public const float IrregularBackOffPx = 44f;
        /// <summary>The call itself, before the winner is announced.</summary>
        public const float IrregularCallSeconds = 1.8f;
    }
}
