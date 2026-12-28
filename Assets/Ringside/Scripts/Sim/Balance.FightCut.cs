// Balance.FightCut.cs: how a fight is cut for the screen (presentation only; the sim never reads these).
//
// The sim still wrestles every tick, so winners, stats and replays are untouched. FightCut picks which exchanges the
// audience sees, and FightPacer gives each of them its time: slow stretches, then bursts, and a rest after the big ones.
//
// Part of Ringside.Core (noEngineReferences = true): never reference UnityEngine.

namespace Ringside
{
    public static partial class Balance
    {
        // =====================================================================
        // HOW MANY MOVES (moves per minute of real time at 1x, by match beat)
        // =====================================================================
        /// <summary>In MatchBeat order: FeelingOut, Shine, Heat, Comeback, NearFall, Finish. Before the cut every beat ran at 45.</summary>
        public static readonly double[] CutMovesPerMinute = { 11, 17, 14, 32, 30, 30 };
        /// <summary>The beats are budgeted in stretches of about this many ticks, so a long heat keeps something in every part of it.</summary>
        public const int CutStretchTicks = 24;
        /// <summary>Links shown before the first moment of an exchange that must be seen, and the most links of a routine exchange.</summary>
        public const int CutLeadLinks = 2, CutMaxLinks = 5;
        /// <summary>Moves shown at the least between a finisher that failed and the next one.</summary>
        public const int CutMovesBetweenFinishers = 2;

        // =====================================================================
        // WHICH MOVES (score of an exchange, per link)
        // =====================================================================
        /// <summary>A named counter, the start of a known sequence, an exchange that ends with someone on the mat.</summary>
        public const double CutCounterScore = 1.5, CutRecipeScore = 2.0, CutKnockdownScore = 2.5;
        /// <summary>An Irish whip (ropes or corner), and a move the audience saw within the last <see cref="CutRepeatTicks"/> ticks.</summary>
        public const double CutWhipPenalty = 6.0, CutRepeatPenalty = 3.0;
        public const int CutRepeatTicks = 26;
        /// <summary>Per tick between the exchange and the nearest one already shown: keeps the picks spread out.</summary>
        public const double CutGapScore = 0.35;
        public const int CutGapMaxTicks = 12;

        // =====================================================================
        // HOW LONG EACH MOVE GETS (weights; the pacer scales them so the match lasts what its clock says)
        // =====================================================================
        /// <summary>A link that flows into the next one: a hold, a whip, anything else.</summary>
        public const double PaceMidHold = 1.9, PaceMidWhip = 0.7, PaceMidLink = 1.2;
        /// <summary>The end of an exchange: a small shot, a takedown, a big move, a reset or a taunt, a rest hold, a tick without a move.</summary>
        public const double PaceEndStrike = 2.0, PaceEndTakedown = 2.9, PaceEndBig = 4.6, PaceEndReset = 2.2, PaceEndRest = 3.8, PaceQuiet = 1.2;
        /// <summary>Added after a signature, a finisher and a turn (cut-off, fire-up, comeback, hot tag).</summary>
        public const double PaceSignatureBonus = 1.6, PaceFinisherBonus = 2.0, PaceTurnBonus = 0.8;
        /// <summary>By match beat (MatchBeat order): the heat breathes, the comeback and the last stretch run hot.</summary>
        public static readonly double[] PaceBeatFactor = { 1.1, 1.0, 1.25, 0.72, 0.85, 0.85 };
        /// <summary>How far the pacer may stretch or squeeze the weights to land on the clock, and the shortest hold after a link / an exchange.</summary>
        public const double PaceStretchMin = 0.55, PaceStretchMax = 1.7, PaceHoldMid = 0.10, PaceHoldEnd = 0.45;
        /// <summary>Fastest the on-screen clock catches up with the match (clock seconds per second at 1x).</summary>
        public const double ClockCatchUp = 3.0;

        // =====================================================================
        // WIND-UP AND SELLING (animation frames)
        // =====================================================================
        /// <summary>Extra frames a move is held just before it lands: a normal shot, a big one.</summary>
        public const int WindUpFrames = 5, WindUpFramesHeavy = 10;
        /// <summary>A man on the mat stays there and gets up in stages until this many frames before the beat ends; at most this much longer than before.</summary>
        public const int SellLeadFrames = 14, SellStretchMaxFrames = 200;
        /// <summary>A hold on the mat is kept on until this many frames before the beat ends (the release and getting up), at most this much longer than
        /// before (a clinic, any other match); one frame of its struggle.</summary>
        public const int HoldLeadFrames = 50, HoldKeepClinicFrames = 420, HoldKeepFrames = 150, HoldStruggleFrames = 16;
        /// <summary>Share of the longer sell spent sitting up and on one knee (the rest is flat on the mat).</summary>
        public const float SellSeatedShare = 0.16f, SellKneelShare = 0.20f;
        /// <summary>Calling for a signature or a finisher before it (seconds in play-rate units).</summary>
        public const float SignalSeconds = 0.75f, SignalFinisherSeconds = 1.0f;
        /// <summary>The attacker works the crowd over a downed man when at least this much of the beat is left (seconds, play-rate units).</summary>
        public const float BusinessMinSeconds = 1.1f;
        /// <summary>Between exchanges the two back off this much further (world units each) and circle, then close in again this long before the next one.</summary>
        public const float BreathSpacing = 0.7f, BreathDrift = 0.8f, BreathCloseSeconds = 0.35f;
        /// <summary>The longest both men stand ready before the next exchange starts anyway.</summary>
        public const float StandMaxSeconds = 0.6f;

        /// <summary>Frames both men stay down after a kick-out at one, at two, at 2.9 and out of a finisher; then this much to stand up.</summary>
        public const int KickoutDownOne = 30, KickoutDownTwo = 66, KickoutDownClose = 105, KickoutDownFinisher = 125;
        public const float KickoutHoldSeconds = 0.35f;
    }
}
