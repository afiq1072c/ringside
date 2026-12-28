// Balance.Sequences.cs: sequential wrestling (docs/sequential_wrestling_research.md).
//
// Exchanges are chains of links through ring positions (SequenceCatalog): the man in control of a position keeps
// acting until the exchange reaches an end state (both standing apart, or one man down). A missed link is cut off by
// the defender's NAMED counter (a drop toe hold, a duck, a push off), which may itself be countered (depth caps by
// beat). Chain recipes play whole famous sequences; mirror recipes end in a standoff. All numbers here.
//
// Part of Ringside.Core (noEngineReferences = true): never reference UnityEngine.

namespace Ringside
{
    public static partial class Balance
    {
        /// <summary>Initiative bias toward the man in control of a position (the exchange keeps flowing his way).</summary>
        public const double SeqControlBias = 0.30;
        /// <summary>Chance a free (Neutral) attacker opens an exchange with a positional opener (headlock, whip, gut kick...)
        /// instead of a single standalone move.</summary>
        public const double SeqOpenerChance = 0.60;
        /// <summary>Links an exchange may have before only enders (moves that leave both apart or one man down) are picked.</summary>
        public const int SeqMaxLinks = 4;
        /// <summary>Opener weights: the floor for the whips and the waistlock and the ceiling for the gut kick.</summary>
        public const double SeqSetUpFloor = 0.7, SeqGutKickCeiling = 0.5;
        /// <summary>Weight left on a move the same man just did, and on one of the last few moves by anyone.</summary>
        public const double RepeatOwnMoveWeight = 0.2, RepeatRecentMoveWeight = 0.6;
        /// <summary>Weight left on a move for every time the same man has done it in this match, and the least it can fall to.</summary>
        public const double RepeatMatchWeight = 0.6, RepeatMatchFloor = 0.05;
        /// <summary>When the openers or named counters he has left weigh less than this share of what they started with, he does something plain instead.</summary>
        public const double WornOutShare = 0.5;
        /// <summary>Chance the man who put the other down follows up on the mat (stomp, elbow drop) instead of resetting.</summary>
        public const double SeqDownFollowChance = 0.35;
        /// <summary>Chance a missed link is cut off by a named counter (else the old generic counter).</summary>
        public const double SeqNamedCounterChance = 0.85;
        /// <summary>Base chance the countered man counters the counter (depth 2+), when the beat's depth cap allows.</summary>
        public const double SeqCounterChainChance = 0.30;
        /// <summary>Counter-chain depth cap by beat (FeelingOut, Shine, Heat, Comeback, NearFall, Finish).</summary>
        public static readonly int[] SeqCounterDepthCap = { 1, 1, 1, 1, 2, 3 };
        /// <summary>Chance a regular exchange in an allowed beat is a chain recipe (a whole known sequence).</summary>
        public const double SeqRecipeChance = 0.16;
        /// <summary>Chance a feeling-out chain plays a chain recipe after its lock-up.</summary>
        public const double SeqChainRecipeChance = 0.40;
        /// <summary>Chance a big move missed in the near-fall stretch is cut off by the defender's quick strike.</summary>
        public const double SeqQuickStrikeChance = 0.40;
        /// <summary>Quick strikes per wrestler per match: min + (name hash % span).</summary>
        public const int SeqQuickStrikesMin = 2, SeqQuickStrikesSpan = 3;
        /// <summary>Hit bonus when a wrestler goes back to a big move that was countered earlier (he learned).</summary>
        public const double SeqCallbackBonus = 0.10;
        /// <summary>Commentary: chance a named counter gets its own line, and that the start of a known sequence is called.</summary>
        /// <summary>Highlights: an exchange's score is links + depth x weight (+ bonus for a whole recipe); it makes the reel from the min score.</summary>
        public const double HighlightSequenceDepthWeight = 1.5, HighlightSequenceRecipeBonus = 1.0, HighlightSequenceMinScore = 5.0;
        /// <summary>Presentation: a countered attempt stops this many frames before its hit frame, then freezes for the hit-stop.</summary>
        public const int SeqInterruptLeadFrames = 3, SeqCounterHitStopFrames = 6;
        /// <summary>Presentation: longest wait (match seconds) on a sequence step before moving on.</summary>
        public const float SeqWaitTimeout = 4f;
        /// <summary>Presentation: a hold that is not the end of its exchange (headlock, wristlock, waistlock, tie-up) is held on screen up to this
        /// many frames (60 fps), the two frames of its struggle swapping every <see cref="SeqHoldStruggleFrames"/>, until the next link takes over.</summary>
        public const int SeqHoldLoopFrames = 150, SeqHoldStruggleFrames = 12;
        public const float SeqHoldStruggleLunge = 0.04f;
        public const double CommentarySequenceCounterChance = 0.7, CommentarySequenceRecipeChance = 0.45;
    }
}
