// Balance.Stories.cs: the stories a singles match can tell, and its surprises (Sim/MatchStories.cs, MatchSimulator.Stories.cs).
//
// Part of Ringside.Core (noEngineReferences = true): never reference UnityEngine.

namespace Ringside
{
    public static partial class Balance
    {
        /// <summary>Off = every match is laid out the same way, without surprises.</summary>
        public const bool MatchStoriesEnabled = true;

        /// <summary>A story never changes who wins: the dice are thrown again until the story ends with the winner the plain match
        /// has. After this many tries it is told the plain way.</summary>
        public const int StoryMaxTries = 40;

        // How often each story is told (index = MatchStory; plain and auto are never drawn). Fit to the men and the stakes in MatchStories.
        //                                                        Plain Auto Classic Ambush FalseDawn Domination War   Sprint Clinic Limb  Squash
        public static readonly double[] StoryWeights          = { 0,    0,   1.00,   0.15,  0.90,     0.70,      0.90, 0.80,  0.55,  0.80, 0.35 };
        public static readonly double[] StoryWeightsMainEvent = { 0,    0,   0.80,   0.20,  1.30,     0.90,      1.20, 0.00,  0.60,  0.90, 0.00 };

        /// <summary>The story's last fight: only the big ones, whatever these two told before.</summary>
        public static readonly double[] StoryWeightsShowdown  = { 0,    0,   0.00,   0.30,  1.50,     0.70,      1.50, 0.00,  0.00,  0.00, 0.00 };

        /// <summary>The man who lost the last meeting jumps the other at the bell: weight added at a full rivalry meter.</summary>
        public const double StoryAmbushRivalry = 1.6;
        /// <summary>Gap between the two stat averages that makes a favorite (for squashes and upsets).</summary>
        public const double StoryFavoriteGap = 4.0;
        public const double StorySquashGapWeight = 0.9, StoryUpsetWeight = 1.0;
        public const double StoryTechnicianClinic = 0.7, StoryTechnicianLimb = 0.5, StoryQuickSprint = 0.5, StoryHeavyWar = 0.4;

        /// <summary>Length of a story next to a plain match.</summary>
        public const double StorySprintLength = 0.68, StorySquashLength = 0.60, StoryLongLength = 1.07;
        public const double StoryLimbDamage = 1.7;

        /// <summary>How often the winner's comeback is never stopped again (only counts when it is the winner who comes back).</summary>
        public const double ComebackHoldsChance = 0.6;

        // ---- surprises: at most one a match
        public const double SurpriseChance = 0.58, SurpriseChanceMainEvent = 0.66;
        //                                                            None DoubleDown Stolen AtOne LimbGives BackAtNine EarlyTry FlashPin
        public static readonly double[] SurpriseWeights          = {  0,   1.0,       0.9,   0.9,  0.9,      0.8,       0.6,     0.35 };
        public static readonly double[] SurpriseWeightsMainEvent = {  0,   1.2,       1.2,   1.0,  1.3,      0.8,       0.5,     0.00 };
        /// <summary>The story's last fight always has one, of the kind people talk about.</summary>
        public static readonly double[] SurpriseWeightsShowdown  = {  0,   1.3,       1.3,   1.0,  0.0,      0.0,       0.0,     0.00 };
        public const int DoubleDownCountMin = 6, DoubleDownCountMax = 9;
        /// <summary>Damage to a body part before it can give out on him.</summary>
        public const double LimbGivesOutDamage = 7.0;
        /// <summary>From this much damage to one part he holds it whenever he stands still, and limps on a leg: early in a match about
        /// one body part, only after a long beating in any other (a match ends around 60 to 120).</summary>
        public const double HurtShowsDamage = 90.0, HurtShowsDamageLimb = 12.0, HurtShowsDamagePlan = 10.0;
        /// <summary>A match about one body part picks one that reads from the back row: Arm, Leg, Back, Neck.</summary>
        public static readonly double[] LimbPartWeights = { 0.30, 0.62, 0.08, 0.0 };
        /// <summary>Standing still: frames he holds what hurts, then frames he stands up straight, over and over.</summary>
        public const int HurtHoldFrames = 110, HurtRestFrames = 50, HurtSwapFrames = 28;
        /// <summary>A limping step takes this many times as long as a normal one, and he is this much slower.</summary>
        public const double LimpStepFactor = 1.6;
        public const float LimpSpeed = 0.7f;
        /// <summary>How much likelier a move is shown as one that hurts the part being worked on.</summary>
        public const double WorksThePartWeight = 9.0;
        // ---- the attack before the bell: frames
        public const int AmbushTauntFrames = 34, AmbushRunPxPerFrame = 4, AmbushStrideFrames = 6, AmbushRaiseFrames = 8, AmbushStrikeFrames = 12,
                         AmbushBlows = 3, AmbushRiseFrames = 26;
        /// <summary>He is hit from this far behind (px), and slides this far.</summary>
        public const int AmbushReachPx = 20, AmbushSlidePx = 12;
        public const double DefiantKickoutGain = 5.0;
        /// <summary>The first finisher after a rematch bell, by the man who won last time with it: he has seen it before.</summary>
        public const double ScoutedChance = 0.55;
        public const float DoubleDownBeatSeconds = 0.62f, DoubleDownApartPx = 84f;
        /// <summary>Time these take on screen on top of the move (for the pacer).</summary>
        public const double EstDoubleDownSeconds = 7.0, EstLimbGivesSeconds = 2.6;
        public const double HighlightSurpriseWeight = 2.8;
        public const int StoryRematchLineTick = 3;
        // ---- the wrestling clinic: long holds
        /// <summary>In a clinic: how much more often holds are tried and how much less often strikes and flying moves are, until the comeback.</summary>
        public const double StoryClinicHolds = 7.0, StoryClinicStrikes = 0.45;
        /// <summary>In a clinic: how much sooner an exchange with a hold is shown (score per hold), the share of the usual moves a minute, and how much longer a hold lasts (chain hold, ground hold).</summary>
        public const double CutClinicHoldScore = 8.0, CutClinicMoves = 0.8, PaceClinicChainHold = 1.6, PaceClinicHold = 1.9;

        /// <summary>In a clinic: how much likelier a rest hold is shown as a submission hold than as a headlock or a wristlock.</summary>
        public const double ShownClinicHoldWeight = 3.0;

        // ---- what the booth takes as true (CommentaryBank.Claims.cs)
        /// <summary>The better of it: what a big and a small move that lands add, how fast that fades (per tick), and the least a cut-off or a comeback gives.</summary>
        public const double BoothEdgeBig = 3.0, BoothEdgeSmall = 1.0, BoothEdgeFade = 0.92, BoothEdgeLead = 4.0;
        /// <summary>Up to here nobody is on top; from there someone is.</summary>
        public const double BoothEdgeEven = 1.0, BoothEdgeOnTop = 2.0;
        /// <summary>It is slow while at least this share of the last moves (counted in runs of this many) were holds, and in the first ticks.</summary>
        public const double BoothSlowHoldShare = 0.35;
        public const int BoothPaceMoves = 10, BoothFastFromTick = 12;
        /// <summary>Big moves taken before someone looks worn out.</summary>
        public const int BoothWornHits = 3;
        /// <summary>A new pool of booth lines opens after this many matches of a career, and again after twice as many.</summary>
        public const int CommentaryLaterMatches = 25;
        public const double CommentaryLaterShare = 0.6;
        /// <summary>The reserve lines of a pool open one by one, all of them after this many matches of a career.</summary>
        public const int CommentaryAllOpenMatches = 150;
        /// <summary>How often a line the booth has never said goes before the ones it has.</summary>
        public const double CommentaryUnheardFirst = 0.75;
        /// <summary>The booth's facts (big shots taken, moves in a row, the same move again): how often one replaces a routine line, and from when.</summary>
        public const double CommentaryFactChance = 0.3;
        public const int CommentaryFactHits = 5, CommentaryFactStreak = 4;
        /// <summary>Every so many matches of a career the booth mentions the number.</summary>
        public const int CommentaryMilestoneEvery = 25;
        public const double CrowdPopAmbush = 0.8, CrowdPopSurprise = 1.0;
    }
}
